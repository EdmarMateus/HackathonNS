using System.Globalization;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ParametroActuarialService(
    IParametroActuarialRepository parametros,
    IAuditoriaService auditoria,
    IActorContext actor,
    IUnitOfWork unitOfWork,
    IClock? clock = null) : IParametroActuarialService
{
    public const string ImportacaoInvalida = "IMPORTACAO_PARAMETROS_INVALIDA";

    public async Task<IReadOnlyList<ParametroActuarialResponse>> ListAsync(EstadoParametro? estado, EscopoParametro? escopo, CancellationToken ct) =>
        (await parametros.ListAsync(ct)).Where(p => (estado is null || p.Estado == estado) && (escopo is null || p.Escopo == escopo))
            .Select(ToResponse).ToList();

    public async Task<ParametroActuarialResponse> GetAsync(string codigo, CancellationToken ct) =>
        ToResponse(await Obter(codigo, ct));

    public async Task<ParametroActuarialResponse> AlterarAsync(string codigo, AlterarParametroRequest r, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar um parâmetro actuarial");
        var motivo = r.Motivo?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da alteração (fica na auditoria).");
        if (r.Estado is { } e && !Enum.IsDefined(e))
            throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Estado desconhecido (Ilustrativo, Provisorio, Calibrado, Oficial).");
        if (r.OrigemTipo is { } o && !Enum.IsDefined(o))
            throw new ValidacaoException("ORIGEM_INVALIDA", "origemTipo", "Origem desconhecida (NOSSA, INAMET, Backtest, Literatura, EquipaCadeLabs).");
        var p = await Obter(codigo, ct);
        var validoDe = r.ValidoDe ?? p.ValidoDe;
        var validoAte = r.ValidoAte ?? p.ValidoAte;
        if (validoAte is { } ate && ate < validoDe)
            throw new ValidacaoException("PERIODO_INVALIDO", "validoAte", "validoAte tem de ser igual ou posterior a validoDe.");

        var novo = Clonar(p);
        novo.Valor = r.Valor ?? p.Valor;
        novo.Estado = r.Estado ?? p.Estado;
        novo.Justificacao = r.Justificacao?.Trim() ?? p.Justificacao;
        novo.Origem = r.Origem?.Trim() ?? p.Origem;
        novo.OrigemTipo = r.OrigemTipo ?? p.OrigemTipo;
        novo.AprovadoPor = r.AprovadoPor?.Trim() ?? p.AprovadoPor;
        novo.ReferenciaDocumento = r.ReferenciaDocumento?.Trim() ?? p.ReferenciaDocumento;
        novo.Metodo = r.Metodo?.Trim() ?? p.Metodo;
        novo.PeriodoInicio = r.PeriodoInicio ?? p.PeriodoInicio;
        novo.PeriodoFim = r.PeriodoFim ?? p.PeriodoFim;
        novo.IncertezaMin = r.IncertezaMin ?? p.IncertezaMin;
        novo.IncertezaMax = r.IncertezaMax ?? p.IncertezaMax;
        novo.ValidoDe = validoDe;
        novo.ValidoAte = validoAte;
        LancarSeInvalido(novo);

        if (Resumo(novo) == Resumo(p)) return ToResponse(p);
        await NovaVersaoAsync(p, novo, motivo, AccoesAuditoria.AlterarParametroActuarial, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(p);
    }

    public async Task<IReadOnlyList<ParametroVersaoResponse>> ListVersoesAsync(string codigo, CancellationToken ct)
    {
        var p = await Obter(codigo, ct);
        var versoes = (await parametros.ListVersoesAsync(p.Codigo, ct)).Select(ToResponse).ToList();
        if (versoes.All(v => v.Versao != p.Versao)) // parâmetros de antes do P3a: a versão em vigor ainda não tem fotografia
            versoes.Insert(0, ToResponse(Fotografia(p, "Versão em vigor (sem histórico gravado antes do P3a).", "Sistema")));
        return versoes;
    }

    public const string EstadoSoPorHomologacao = "PARAMETRO_ESTADO_SO_POR_HOMOLOGACAO";
    public const string SemJustificacao = "PARAMETRO_SEM_JUSTIFICACAO";

    /// <summary>Pendente: Ilustrativo ou Provisório, ou (mesmo confirmado) sem justificação ou sem fonte.</summary>
    private static bool Pendente(ParametroActuarial p) =>
        !RegrasParametro.Confirmado(p.Estado) || string.IsNullOrWhiteSpace(p.Justificacao) || string.IsNullOrWhiteSpace(p.Origem);

    public async Task<ParametrosPendentesResumoResponse> PendentesResumoAsync(CancellationToken ct)
    {
        var pendentes = (await parametros.ListAsync(ct)).Where(Pendente).ToList();
        var porEstado = Enum.GetValues<EstadoParametro>().ToDictionary(e => e.ToString(), e => pendentes.Count(p => p.Estado == e));
        return new ParametrosPendentesResumoResponse(pendentes.Count, porEstado,
            pendentes.Count(p => string.IsNullOrWhiteSpace(p.Justificacao)), pendentes.Count(p => string.IsNullOrWhiteSpace(p.Origem)));
    }

    public async Task<string> ModeloCsvAsync(CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(string.Join(",", CsvParametros.Colunas.Concat(CsvParametros.ColunasOpcionais))).Append('\n');
        foreach (var p in (await parametros.ListAsync(ct)).Where(p => !RegrasParametro.Confirmado(p.Estado)).OrderBy(p => p.Codigo))
            sb.Append(Uploads.CsvSeguro.Linha([p.Codigo, Uploads.CsvSeguro.Numero(p.Valor), p.Unidade, p.Estado.ToString(),
                (p.OrigemTipo ?? OrigemParametro.EquipaCadeLabs).ToString(), p.Justificacao, p.ReferenciaDocumento, p.Origem,
                p.ValidoDe.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)])).Append('\n');
        return sb.ToString();
    }

    public async Task<IReadOnlyList<ParametroPendenteResponse>> PendentesAsync(CancellationToken ct) =>
        (await parametros.ListAsync(ct)).Where(Pendente)
            .OrderBy(p => p.Estado).ThenBy(p => p.Codigo)
            .Select(p => new ParametroPendenteResponse(p.Codigo, p.Descricao, p.Valor, p.Unidade, p.Estado, RegrasParametro.Pergunta(p)))
            .ToList();

    public async Task<ImportacaoParametrosResponse> ImportarCsvAsync(string csv, bool gravar, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "importar parâmetros actuariais");
        var linhas = CsvParametros.Ler(csv);
        var resultado = new List<LinhaImportacaoParametroResponse>();
        var aplicar = new List<(ParametroActuarial Actual, ParametroActuarial Novo)>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in linhas)
        {
            var erros = l.Erros.ToList();
            if (l.Codigo.Length > 0 && !vistos.Add(l.Codigo)) erros.Add($"{l.Codigo} aparece mais de uma vez no CSV.");
            var p = l.Codigo.Length == 0 ? null : await parametros.GetByCodigoAsync(l.Codigo, ct);
            if (p is null)
            {
                if (l.Codigo.Length > 0) erros.Add($"PARAMETRO_DESCONHECIDO: {l.Codigo} não existe no registo de parâmetros.");
                resultado.Add(new LinhaImportacaoParametroResponse(l.Linha, l.Codigo, null, null, false, erros));
                continue;
            }
            if (!string.Equals(l.Unidade, p.Unidade, StringComparison.OrdinalIgnoreCase))
                erros.Add($"PARAMETRO_UNIDADE_DIFERENTE: {p.Codigo} está em \"{p.Unidade}\", o CSV traz \"{l.Unidade}\".");
            // T4: o CSV só define Ilustrativo ou Provisório; Calibrado e Oficial só pelo fluxo de homologação (PUT, PodeHomologar).
            if (l.Estado is { } est && RegrasParametro.Confirmado(est))
                erros.Add($"{EstadoSoPorHomologacao}: {l.Codigo} não passa a {est} por CSV; use a homologação (PUT /parametros/{l.Codigo}).");
            if (l.Estado is not null and not EstadoParametro.Ilustrativo && l.Justificacao.Length == 0)
                erros.Add($"{SemJustificacao}: {l.Codigo} {l.Estado} precisa de justificação.");
            if (erros.Count > 0)
            {
                resultado.Add(new LinhaImportacaoParametroResponse(l.Linha, l.Codigo, Resumo(p), null, false, erros,
                    false, p.Valor, l.Valor, l.Avisos));
                continue;
            }
            var novo = Clonar(p);
            novo.Valor = l.Valor!.Value;
            novo.Estado = l.Estado!.Value;
            novo.OrigemTipo = l.Origem!.Value;
            novo.Origem = l.Origem.Value.GetDescription();
            if (l.Justificacao.Length > 0) novo.Justificacao = l.Justificacao;
            if (l.Referencia is not null) novo.ReferenciaDocumento = l.Referencia;
            if (l.Fonte is not null) novo.Origem = l.Fonte;
            if (l.Vigencia is { } vig) novo.ValidoDe = vig;
            erros.AddRange(RegrasParametro.Validar(novo));
            var alterada = erros.Count == 0 && Resumo(novo) != Resumo(p);
            var avisos = (l.Avisos ?? []).ToList();
            if (novo.Estado == EstadoParametro.Ilustrativo) avisos.Add($"{RegrasParametro.AvisoIlustrativo}: {l.Codigo} continua ilustrativo.");
            if (erros.Count == 0 && !alterada) avisos.Add("SEM_ALTERACAO: igual ao valor em vigor; não cria versão.");
            resultado.Add(new LinhaImportacaoParametroResponse(l.Linha, l.Codigo, Resumo(p), erros.Count == 0 ? Resumo(novo) : null, alterada, erros,
                erros.Count == 0, p.Valor, novo.Valor, avisos));
            if (alterada) aplicar.Add((p, novo));
        }

        var valida = resultado.All(x => x.Erros.Count == 0);
        if (gravar && !valida)
            throw new ValidacaoException(ImportacaoInvalida, "O CSV tem erros: nada foi gravado. Corrija as linhas indicadas.",
                resultado.Where(x => x.Erros.Count > 0).ToDictionary(x => $"linha {x.Linha}", x => x.Erros.ToArray()));
        if (gravar && aplicar.Count > 0)
        {
            foreach (var (actual, novo) in aplicar)
                await NovaVersaoAsync(actual, novo, "Importação da tabela de parâmetros (CSV).", AccoesAuditoria.ImportarParametrosActuariais, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return new ImportacaoParametrosResponse(gravar && valida, valida, linhas.Count, aplicar.Count, resultado, gravar ? "aplicar" : "previa");
    }

    public async Task<IReadOnlyList<string>> RegistarUsoAsync(TipoEntidadeParametro tipo, Guid entidadeId,
        IReadOnlyCollection<ParametroActuarial> usados, IReadOnlyDictionary<string, string>? motivos, CancellationToken ct)
    {
        var avisos = tipo == TipoEntidadeParametro.Produto
            ? RegrasParametro.ValidarPublicacao(usados, motivos)
            : RegrasParametro.Avisos(usados);
        foreach (var p in usados)
        {
            // A versão usada tem de ficar fotografada, para o cálculo antigo não depender do valor em vigor.
            if (await parametros.GetVersaoAsync(p.Codigo, p.Versao, ct) is null)
                await parametros.AddVersaoAsync(Fotografia(p, p.Versao == 1 ? "Valor inicial." : "Versão em vigor (sem histórico gravado antes do P3a).", "Sistema"), ct);
            string? motivo = null;
            motivos?.TryGetValue(p.Codigo, out motivo);
            await parametros.AddLigacaoAsync(new LigacaoParametro
            {
                EntidadeTipo = tipo, EntidadeId = entidadeId, ParametroCodigo = p.Codigo, VersaoParametro = p.Versao,
                EstadoNaAltura = p.Estado, MotivoNaoOficial = RegrasParametro.Confirmado(p.Estado) ? null : motivo?.Trim()
            }, ct);
        }
        return avisos;
    }

    public async Task<IReadOnlyList<ParametroActuarial>> EmVigorAsync(IEnumerable<string> codigos, CancellationToken ct)
    {
        var hoje = clock?.Hoje ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var r = new List<ParametroActuarial>();
        foreach (var codigo in codigos.Distinct(StringComparer.OrdinalIgnoreCase))
            if (await parametros.GetByCodigoAsync(codigo, ct) is { } p && p.ValidoDe <= hoje && (p.ValidoAte is null || p.ValidoAte >= hoje))
                r.Add(p);
        return r;
    }

    public async Task<IReadOnlyList<ParametroVersaoResponse>> UsadosAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct)
    {
        var r = new List<ParametroVersaoResponse>();
        foreach (var l in await parametros.ListLigacoesAsync(tipo, entidadeId, ct))
        {
            var v = await parametros.GetVersaoAsync(l.ParametroCodigo, l.VersaoParametro, ct)
                ?? throw new NotFoundException($"Versão {l.VersaoParametro} de {l.ParametroCodigo} não encontrada.");
            r.Add(ToResponse(v));
        }
        return r;
    }

    private async Task<ParametroActuarial> Obter(string codigo, CancellationToken ct) =>
        await parametros.GetByCodigoAsync(codigo, ct) ?? throw new NotFoundException($"Parâmetro {codigo} não encontrado.");

    private static void LancarSeInvalido(ParametroActuarial p)
    {
        var erros = RegrasParametro.Validar(p);
        if (erros.Count == 0) return;
        var codigo = erros[0][..erros[0].IndexOf(':')];
        throw new ValidacaoException(codigo, erros[0][(codigo.Length + 2)..], new Dictionary<string, string[]> { [p.Codigo] = erros.ToArray() });
    }

    /// <summary>Fotografa a versão anterior (se ainda não estiver), copia os campos novos, sobe a versão e audita.</summary>
    private async Task NovaVersaoAsync(ParametroActuarial p, ParametroActuarial novo, string motivo, string accao, CancellationToken ct)
    {
        if (await parametros.GetVersaoAsync(p.Codigo, p.Versao, ct) is null)
            await parametros.AddVersaoAsync(Fotografia(p, p.Versao == 1 ? "Valor inicial." : "Versão anterior ao registo de versões (P3a).", "Sistema"), ct);
        var antes = Resumo(p);
        Copiar(novo, p);
        p.Versao++;
        await parametros.AddVersaoAsync(Fotografia(p, motivo, actor.Nome), ct);
        await auditoria.RegistarAsync(accao, EntidadesAuditoria.ParametroActuarial, p.Id,
            $"{p.Codigo}. Antes: {antes}. Depois: {Resumo(p)} (versão {p.Versao}). Motivo: {motivo}", ct);
    }

    private static ParametroActuarial Clonar(ParametroActuarial p)
    {
        var c = new ParametroActuarial { Id = p.Id, Codigo = p.Codigo, Descricao = p.Descricao, Unidade = p.Unidade, Escopo = p.Escopo, EscopoId = p.EscopoId, Versao = p.Versao };
        Copiar(p, c);
        return c;
    }

    /// <summary>Copia os campos que uma versão pode mudar.</summary>
    private static void Copiar(ParametroActuarial de, ParametroActuarial para)
    {
        para.Valor = de.Valor; para.Estado = de.Estado; para.OrigemTipo = de.OrigemTipo; para.Origem = de.Origem;
        para.Justificacao = de.Justificacao; para.Metodo = de.Metodo; para.PeriodoInicio = de.PeriodoInicio; para.PeriodoFim = de.PeriodoFim;
        para.IncertezaMin = de.IncertezaMin; para.IncertezaMax = de.IncertezaMax; para.ValidoDe = de.ValidoDe; para.ValidoAte = de.ValidoAte;
        para.AprovadoPor = de.AprovadoPor; para.ReferenciaDocumento = de.ReferenciaDocumento; para.ValorMin = de.ValorMin; para.ValorMax = de.ValorMax;
    }

    private static ParametroActuarialVersao Fotografia(ParametroActuarial p, string motivo, string por) => new()
    {
        ParametroActuarialId = p.Id, Codigo = p.Codigo, Versao = p.Versao, Valor = p.Valor, Unidade = p.Unidade, Estado = p.Estado,
        OrigemTipo = p.OrigemTipo, Origem = p.Origem, Justificacao = p.Justificacao, Metodo = p.Metodo, PeriodoInicio = p.PeriodoInicio,
        PeriodoFim = p.PeriodoFim, IncertezaMin = p.IncertezaMin, IncertezaMax = p.IncertezaMax, ValidoDe = p.ValidoDe, ValidoAte = p.ValidoAte,
        AprovadoPor = p.AprovadoPor, ReferenciaDocumento = p.ReferenciaDocumento, Motivo = motivo, CriadaPor = por
    };

    private static string Resumo(ParametroActuarial p) =>
        $"{p.Valor.ToString(CultureInfo.InvariantCulture)} {p.Unidade}, {p.Estado.GetDescription().ToLowerInvariant()}, " +
        $"válido de {p.ValidoDe:yyyy-MM-dd}{(p.ValidoAte is { } a ? $" a {a:yyyy-MM-dd}" : "")}, origem \"{p.Origem}\"" +
        (p.OrigemTipo is { } ot ? $" ({ot.GetDescription()})" : "") +
        (p.AprovadoPor is { } ap ? $", aprovado por {ap}" : "") + (p.ReferenciaDocumento is { } d ? $", ref. {d}" : "") +
        (p.Metodo is { } m ? $", método \"{m}\"" : "") +
        (p.PeriodoInicio is { } pi ? $", dados de {pi:yyyy-MM-dd} a {p.PeriodoFim:yyyy-MM-dd}" : "") +
        (p.IncertezaMin is { } imin ? $", incerteza {RegrasParametro.Num(imin)} a {(p.IncertezaMax is { } imax ? RegrasParametro.Num(imax) : "?")}" : "") +
        $", justificação \"{p.Justificacao}\"";

    public static ParametroActuarialResponse ToResponse(ParametroActuarial p) =>
        new(p.Id, p.Codigo, p.Descricao, p.Valor, p.Unidade, p.Escopo, p.EscopoId, p.Estado, p.Origem, p.Justificacao, p.Versao,
            p.ValidoDe, p.ValidoAte, p.AprovadoPor, p.ReferenciaDocumento, p.Incerteza, p.Metodo, p.PeriodoInicio, p.PeriodoFim,
            p.OrigemTipo, p.IncertezaMin, p.IncertezaMax, p.ValorMin, p.ValorMax);

    private static ParametroVersaoResponse ToResponse(ParametroActuarialVersao v) =>
        new(v.Codigo, v.Versao, v.Valor, v.Unidade, v.Estado, v.OrigemTipo, v.Origem, v.Justificacao, v.Metodo, v.PeriodoInicio, v.PeriodoFim,
            v.IncertezaMin, v.IncertezaMax, v.ValidoDe, v.ValidoAte, v.AprovadoPor, v.ReferenciaDocumento, v.Motivo, v.CriadaPor, v.CreatedAt);
}
