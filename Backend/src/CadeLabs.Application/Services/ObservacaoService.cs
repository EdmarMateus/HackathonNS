using System.Security.Cryptography;
using System.Text;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public class ObservacaoService(
    IFonteDadosRepository fontes,
    IVersaoConjuntoDadosRepository versoes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IFicheiroRecebidoRepository ficheiros,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesObservacoes opcoes,
    IUnitOfWork unitOfWork) : IObservacaoService
{
    public const string CodigoImportacaoInvalida = "IMPORTACAO_INVALIDA";
    public const int MaxDiasConsulta = 366;

    public async Task<IngestaoObservacoesResponse> ImportarCsvAsync(string nomeFicheiro, byte[] conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "importar observações de chuva");
        if (conteudo.Length == 0)
            throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "O ficheiro está vazio.");
        if (conteudo.Length > opcoes.MaxBytesPorFicheiro)
            throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro tem mais de {opcoes.MaxBytesPorFicheiro} bytes.");

        var hash = Convert.ToHexString(SHA256.HashData(conteudo)).ToLowerInvariant();
        string texto;
        try { texto = new UTF8Encoding(false, true).GetString(conteudo); }
        catch (DecoderFallbackException)
        { throw new ValidacaoException("CODIFICACAO_INVALIDA", "ficheiro", "O ficheiro não está em UTF-8."); }

        var leitura = new ImportadorFicheiroAdapter(texto, opcoes).Ler();
        if (leitura.Erros.Count > 0)
            throw new ValidacaoException(CodigoImportacaoInvalida, "O ficheiro tem erros: nada foi gravado.", leitura.Erros);

        IngestaoObservacoesResponse resposta = null!;
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var ficheiroNovo = !await ficheiros.ExistsByHashAsync(hash, ct);
            if (ficheiroNovo)
            {
                await ficheiros.AddAsync(new FicheiroRecebido
                {
                    Hash = hash,
                    Nome = string.IsNullOrWhiteSpace(nomeFicheiro) ? "observacoes.csv" : nomeFicheiro.Trim()[..Math.Min(nomeFicheiro.Trim().Length, 200)],
                    Contrato = ObservacaoV1.Contrato,
                    Conteudo = conteudo,
                    RecebidoEm = clock.AgoraUtc,
                    RecebidoPor = actor.Nome
                }, ct);
            }
            resposta = (await IngerirAsync(leitura.Observacoes, hash, ct)) with { FicheiroNovo = ficheiroNovo };
        }, ct);
        return resposta;
    }

    public async Task<IngestaoObservacoesResponse> IngerirAsync(IReadOnlyList<ObservacaoV1> lote, string hashOrigem, CancellationToken ct)
    {
        if (lote.Count == 0)
            throw new ValidacaoException("SEM_OBSERVACOES", "observacoes", "Não há observações para ingerir.");
        if (string.IsNullOrWhiteSpace(hashOrigem))
            throw new ValidacaoException("HASH_EM_FALTA", "hashOrigem", "Cada observação tem de indicar o hash do ficheiro de origem.");

        var erros = new Dictionary<string, List<string>>();
        void Erro(ObservacaoV1 o, string campo, string codigo, string mensagem)
        {
            var chave = o.Linha is { } l ? $"linha {l}: {campo}" : $"{o.Local} {o.Inicio:yyyy-MM-dd}: {campo}";
            if (!erros.TryGetValue(chave, out var lista)) erros[chave] = lista = [];
            lista.Add($"{codigo}: {mensagem}");
        }

        // 1. Validar tudo antes de gravar (tudo ou nada).
        var fontesPorCodigo = new Dictionary<string, FonteDados?>(StringComparer.OrdinalIgnoreCase);
        var locaisPorCodigo = new Dictionary<string, LocalObservacao?>(StringComparer.OrdinalIgnoreCase);
        var validas = new List<(ObservacaoV1 O, FonteDados F, LocalObservacao L, Granularidade G)>();
        foreach (var o in lote)
        {
            if (!fontesPorCodigo.TryGetValue(o.Fonte, out var fonte))
                fontesPorCodigo[o.Fonte] = fonte = await fontes.GetByCodigoAsync(o.Fonte.Trim(), ct);
            if (!locaisPorCodigo.TryGetValue(o.Local, out var local))
                locaisPorCodigo[o.Local] = local = await locais.GetByCodigoAsync(o.Local.Trim(), ct);

            var ok = true;
            if (fonte is null) { Erro(o, "fonte", "FONTE_DESCONHECIDA", $"Não há nenhuma fonte com o código \"{o.Fonte}\" (ver GET /api/v1/fontes)."); ok = false; }
            if (local is null) { Erro(o, "local", "LOCAL_DESCONHECIDO", $"Não há nenhum local de observação com o código \"{o.Local}\"."); ok = false; }
            if (string.IsNullOrWhiteSpace(o.Versao) || o.Versao.Trim().Length > 40) { Erro(o, "versao", "VERSAO_INVALIDA", "Versão vazia ou com mais de 40 caracteres."); ok = false; }

            var granularidade = PeriodoObservacao.Classificar(o.Inicio, o.Fim);
            if (granularidade is null)
            {
                Erro(o, "fim", "PERIODO_INVALIDO", "O período tem de ser um dia (início = fim) ou uma pêntada (1–5, 6–10, 11–15, 16–20, 21–25, 26–fim do mês).");
                ok = false;
            }
            else if (fonte is not null && granularidade != fonte.ResolucaoTemporal)
            {
                Erro(o, "fim", "GRANULARIDADE_DIFERENTE_DA_FONTE",
                    $"A fonte {fonte.Codigo} publica valores {fonte.ResolucaoTemporal.GetDescription().ToLowerInvariant()}s; esta linha é {granularidade.Value.GetDescription().ToLowerInvariant()}.");
                ok = false;
            }

            if (o.Milimetros is { } mm)
            {
                var limite = opcoes.LimiteMmPorDia * PeriodoObservacao.Dias(o.Inicio, o.Fim);
                if (mm < 0) { Erro(o, "mm", "MM_NEGATIVO", "A chuva acumulada não pode ser negativa."); ok = false; }
                else if (o.Inicio <= o.Fim && mm > limite)
                { Erro(o, "mm", "MM_FORA_DO_PLAUSIVEL", $"{mm.ToMm()} passa o limite de plausibilidade ({limite.ToMm()} para o período)."); ok = false; }
                if (mm.Scale > opcoes.MaxCasasDecimaisMm)
                { Erro(o, "mm", "MM_CASAS_DECIMAIS", $"No máximo {opcoes.MaxCasasDecimaisMm} casas decimais (o valor não é arredondado na entrada)."); ok = false; }
            }

            if (ok) validas.Add((o, fonte!, local!, granularidade!.Value));
        }

        // Duplicados no próprio lote: a mesma chave com valores diferentes é ambígua.
        foreach (var grupo in validas.GroupBy(v => (v.F.Id, Versao: v.O.Versao.Trim(), v.L.Id, v.O.Inicio, v.O.Fim)).Where(g => g.Count() > 1))
            if (grupo.Select(v => v.O.Milimetros).Distinct().Count() > 1)
                foreach (var v in grupo.Skip(1))
                    Erro(v.O, "mm", "DUPLICADO_COM_VALOR_DIFERENTE", "O mesmo local e período aparece mais de uma vez com valores diferentes.");

        // 2. Comparar com o que já está gravado (mesma fonte, versão, local e período).
        var versoesPorChave = new Dictionary<(Guid, string), VersaoConjuntoDados?>();
        async Task<VersaoConjuntoDados?> Versao(Guid fonteId, string versao)
        {
            if (!versoesPorChave.TryGetValue((fonteId, versao), out var v))
                versoesPorChave[(fonteId, versao)] = v = await versoes.GetAsync(fonteId, versao, ct);
            return v;
        }

        var existentes = new Dictionary<(Guid VersaoId, Guid LocalId, DateOnly, DateOnly), ObservacaoPrecipitacao>();
        foreach (var porLocal in validas.GroupBy(v => v.L.Id))
        {
            var lista = await observacoes.ListAsync(porLocal.Key, porLocal.Min(v => v.O.Inicio), porLocal.Max(v => v.O.Fim), ct);
            foreach (var e in lista) existentes[(e.VersaoId, e.LocalObservacaoId, e.Inicio, e.Fim)] = e;
        }

        var aGravar = new List<(ObservacaoV1 O, FonteDados F, LocalObservacao L, Granularidade G)>();
        var jaExistentes = 0;
        var chavesVistas = new HashSet<(Guid, string, Guid, DateOnly, DateOnly)>();
        foreach (var v in validas)
        {
            var versaoTexto = v.O.Versao.Trim();
            if (!chavesVistas.Add((v.F.Id, versaoTexto, v.L.Id, v.O.Inicio, v.O.Fim))) { jaExistentes++; continue; }
            var versao = await Versao(v.F.Id, versaoTexto);
            if (versao is not null && existentes.TryGetValue((versao.Id, v.L.Id, v.O.Inicio, v.O.Fim), out var gravada))
            {
                if (gravada.Milimetros == v.O.Milimetros) { jaExistentes++; continue; }
                Erro(v.O, "mm", "CONFLITO_MESMA_VERSAO",
                    $"Já existe um valor diferente para este local e período na versão {versaoTexto} ({Texto(gravada.Milimetros)}). " +
                    "Uma versão publicada não muda: uma correcção chega como versão nova.");
                continue;
            }
            aGravar.Add(v);
        }

        if (erros.Count > 0)
            throw new ValidacaoException(CodigoImportacaoInvalida, "Há observações inválidas: nada foi gravado.",
                erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));

        // 3. Gravar.
        var agora = clock.AgoraUtc;
        var emFalta = 0;
        foreach (var v in aGravar)
        {
            var versaoTexto = v.O.Versao.Trim();
            var versao = await Versao(v.F.Id, versaoTexto);
            if (versao is null)
            {
                versao = new VersaoConjuntoDados { FonteDadosId = v.F.Id, Versao = versaoTexto, Estado = EstadoVersao.Preliminar };
                await versoes.AddAsync(versao, ct);
                versoesPorChave[(v.F.Id, versaoTexto)] = versao;
            }
            if (v.O.Milimetros is null) emFalta++;
            await observacoes.AddAsync(new ObservacaoPrecipitacao
            {
                FonteDadosId = v.F.Id,
                VersaoId = versao.Id,
                LocalObservacaoId = v.L.Id,
                Inicio = v.O.Inicio,
                Fim = v.O.Fim,
                Granularidade = v.G,
                Milimetros = v.O.Milimetros,
                Qualidade = Qualidade(v.O.Milimetros, versao.Estado),
                IngeridaEm = agora,
                HashOrigem = hashOrigem
            }, ct);
        }

        var mensagem = $"{lote.Count} lidas: {aGravar.Count} gravadas ({emFalta} em falta, sem valor), {jaExistentes} já existiam e foram ignoradas.";
        await auditoria.RegistarAsync(AccoesAuditoria.ImportarObservacoes, EntidadesAuditoria.Observacao, null,
            $"Ingestão {ObservacaoV1.Contrato}, ficheiro sha256 {hashOrigem}. Antes: {jaExistentes} destas observações já gravadas. " +
            $"Depois: {aGravar.Count} novas ({emFalta} em falta). Fontes: {string.Join(", ", aGravar.Select(v => v.F.Codigo).Distinct())}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new IngestaoObservacoesResponse(hashOrigem, true, lote.Count, aGravar.Count, jaExistentes, emFalta, mensagem);
    }

    public async Task<IReadOnlyList<ObservacaoPrecipitacaoResponse>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (PeriodoObservacao.Dias(inicio, fim) > MaxDiasConsulta)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {MaxDiasConsulta} dias por consulta.");
        var local = await locais.GetByIdAsync(localId, ct) ?? throw new NotFoundException("Local de observação não encontrado.");

        var lista = await observacoes.ListAsync(local.Id, inicio, fim, ct);
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var porVersao = (await versoes.ListByIdsAsync(lista.Select(o => o.VersaoId).Distinct().ToList(), ct)).ToDictionary(v => v.Id);

        return lista.Select(o =>
        {
            var f = porFonte[o.FonteDadosId];
            var v = porVersao[o.VersaoId];
            return new ObservacaoPrecipitacaoResponse(o.Id, f.Codigo, f.Nome, v.Versao, v.Estado, local.Codigo, o.Inicio, o.Fim,
                o.Granularidade, o.Milimetros, o.Qualidade, o.IngeridaEm, o.HashOrigem, Explicar(o, f, v));
        }).ToList();
    }

    /// <summary>Qualidade à entrada. Atrasado e Divergente são marcados mais tarde (comparação entre fontes).</summary>
    public static QualidadeObservacao Qualidade(decimal? milimetros, EstadoVersao estadoVersao) =>
        milimetros is null ? QualidadeObservacao.EmFalta
        : estadoVersao == EstadoVersao.Final ? QualidadeObservacao.Actualizado
        : QualidadeObservacao.Preliminar;

    private static string Texto(decimal? mm) => mm is { } v ? v.ToMm() : "em falta";

    private static string Explicar(ObservacaoPrecipitacao o, FonteDados f, VersaoConjuntoDados v)
    {
        var periodo = o.Inicio == o.Fim ? $"em {o.Inicio.ToData()}" : $"de {o.Inicio.ToData()} a {o.Fim.ToData()}";
        var origem = $"{f.Nome}, versão {v.Versao} ({v.Estado.GetDescription().ToLowerInvariant()})";
        return o.Milimetros is { } mm
            ? $"Chuva acumulada {periodo}: {mm.ToMm()} ({origem})."
            : $"Chuva acumulada {periodo}: sem valor, em falta na fonte ({origem}). Não é contada como zero.";
    }
}
