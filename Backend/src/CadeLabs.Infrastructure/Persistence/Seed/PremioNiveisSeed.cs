using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Fecho T5: os produtos de seca semeados passam a cotar por níveis (PremioNiveisCalculator). Idempotente:
/// 1. Probabilidades ilustrativas dos níveis: se ainda estiverem nos valores do exemplo P3a (30/15/5 %), cria uma versão nova com
///    8/3/1 % (D8: prémio por níveis próximo do prémio por taxa). Valores alterados por alguém não se tocam.
/// 2. Cada produto de seca activo cuja versão não tenha ligados os NIVEL_n_* e CARREGAMENTO_TOTAL_PCT ganha uma versão nova
///    (a anterior fica inactiva) com esses parâmetros ligados (LigacaoParametro). Propostas e apólices já emitidas não mudam:
///    usam a fotografia das regras.
/// </summary>
public static class PremioNiveisSeed
{
    public const string Justificacao = "valor ilustrativo, a substituir pelos números oficiais da NOSSA";
    public const string Por = "Sistema (dados de referência)";

    /// <summary>Probabilidades do exemplo P3a e as novas (D8). Nível → (antiga, nova), em %.</summary>
    public static readonly IReadOnlyDictionary<int, (decimal Antiga, decimal Nova)> Probabilidades =
        new Dictionary<int, (decimal, decimal)> { [1] = (30m, 8m), [2] = (15m, 3m), [3] = (5m, 1m) };

    public static async Task SeedAsync(AppDbContext context, DateTime agora, CancellationToken ct)
    {
        await AjustarProbabilidadesAsync(context, agora, ct);
        await PublicarVersoesAsync(context, agora, ct);
    }

    private static async Task AjustarProbabilidadesAsync(AppDbContext context, DateTime agora, CancellationToken ct)
    {
        foreach (var (nivel, (antiga, nova)) in Probabilidades)
        {
            var codigo = CodigosParametros.NivelProbabilidadePct(nivel);
            var p = await context.ParametrosActuariais.FirstOrDefaultAsync(x => x.Codigo == codigo, ct);
            if (p is null || p.Estado != EstadoParametro.Ilustrativo || p.Valor != antiga) continue;
            await FotografarAsync(context, p, p.Versao == 1 ? "Valor inicial." : "Versão anterior.", ct);
            var antes = $"{p.Valor} {p.Unidade}";
            p.Valor = nova;
            p.Justificacao = Justificacao;
            p.Versao++;
            p.UpdatedAt = agora;
            context.ParametrosActuariaisVersoes.Add(Fotografia(p, "Fecho T5: probabilidade ilustrativa ajustada para o prémio por níveis (D8)."));
            context.RegistosAuditoria.Add(new RegistoAuditoria
            {
                Em = agora, Perfil = PerfilActor.Sistema, Actor = Por, Accao = AccoesAuditoria.AlterarParametroActuarial,
                Entidade = EntidadesAuditoria.ParametroActuarial, EntidadeId = p.Id,
                Detalhe = $"{codigo}: {antes} → {p.Valor} {p.Unidade} (versão {p.Versao}). Motivo: prémio por níveis plausível face ao prémio por taxa (D8)."
            });
        }
        await context.SaveChangesAsync(ct);
    }

    private static async Task PublicarVersoesAsync(AppDbContext context, DateTime agora, CancellationToken ct)
    {
        var necessarios = PremioNiveisCalculator.CodigosNecessarios;
        var produtos = await context.ProdutosSeguro.Include(p => p.Fases)
            .Where(p => p.Activo && p.Risco == RiscoCoberto.Seca).ToListAsync(ct);
        foreach (var anterior in produtos)
        {
            var ligados = await context.LigacoesParametro
                .Where(l => l.EntidadeTipo == TipoEntidadeParametro.Produto && l.EntidadeId == anterior.Id)
                .Select(l => l.ParametroCodigo).ToListAsync(ct);
            if (necessarios.All(c => ligados.Contains(c))) continue;

            var hoje = DateOnly.FromDateTime(agora);
            var usados = await context.ParametrosActuariais
                .Where(p => CodigosParametros.Premio.Contains(p.Codigo) && p.ValidoDe <= hoje && (p.ValidoAte == null || p.ValidoAte >= hoje))
                .ToListAsync(ct);
            if (!necessarios.All(c => usados.Any(u => u.Codigo == c))) continue; // sem os parâmetros não publica (nunca inventa)

            var raiz = anterior.RaizId;
            var versao = await context.ProdutosSeguro.Where(p => p.Id == raiz || p.ProdutoRaizId == raiz).MaxAsync(p => p.Versao, ct) + 1;
            // Inactivar e gravar antes de inserir: o índice único "uma activa por cultura" não deixa ter duas.
            anterior.Activo = false;
            anterior.ProdutoRaizId ??= anterior.Id;
            await context.SaveChangesAsync(ct);

            var nova = new ProdutoSeguro
            {
                Nome = $"{NomeBase(anterior.Nome)} · v{versao}",
                Cultura = anterior.Cultura,
                TaxaPremio = anterior.TaxaPremio,
                MargemPercentual = anterior.MargemPercentual,
                ImpostoPercentual = anterior.ImpostoPercentual,
                CapitalPorHectare = anterior.CapitalPorHectare,
                PrazoAdesaoDiasAposSementeira = anterior.PrazoAdesaoDiasAposSementeira,
                MinimoCoberturaDadosPercentual = anterior.MinimoCoberturaDadosPercentual,
                LimiteAutorizacaoAutomatica = anterior.LimiteAutorizacaoAutomatica,
                RaioMaximoEstacaoKm = anterior.RaioMaximoEstacaoKm,
                Risco = anterior.Risco,
                Campanha = anterior.Campanha,
                RegiaoCodigo = anterior.RegiaoCodigo,
                Activo = true,
                Versao = versao,
                ProdutoRaizId = raiz,
                MotivoAlteracao = "Fecho T5: prémio por níveis (parâmetros NIVEL_n_* e CARREGAMENTO_TOTAL_PCT ilustrativos ligados).",
                CriadoPor = Por,
                CreatedAt = agora,
                Fases = anterior.Fases.Select(f => new FaseCobertura
                {
                    Nome = f.Nome, DiaInicio = f.DiaInicio, DiaFim = f.DiaFim, PesoCapital = f.PesoCapital, Indice = f.Indice,
                    GatilhoMm = f.GatilhoMm, SaidaMm = f.SaidaMm
                }).ToList()
            };
            context.ProdutosSeguro.Add(nova);
            foreach (var p in usados)
            {
                await FotografarAsync(context, p, p.Versao == 1 ? "Valor inicial." : "Versão em vigor.", ct);
                context.LigacoesParametro.Add(new LigacaoParametro
                {
                    EntidadeTipo = TipoEntidadeParametro.Produto, EntidadeId = nova.Id, ParametroCodigo = p.Codigo, VersaoParametro = p.Versao,
                    EstadoNaAltura = p.Estado, MotivoNaoOficial = RegrasParametro.Confirmado(p.Estado) ? null : Justificacao
                });
            }
            context.RegistosAuditoria.Add(new RegistoAuditoria
            {
                Em = agora, Perfil = PerfilActor.Sistema, Actor = Por, Accao = AccoesAuditoria.PublicarVersaoProduto,
                Entidade = EntidadesAuditoria.Produto, EntidadeId = nova.Id,
                Detalhe = $"{nova.Nome} publicada (substitui a v{anterior.Versao}). Motivo: {nova.MotivoAlteracao}"
            });
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task FotografarAsync(AppDbContext context, ParametroActuarial p, string motivo, CancellationToken ct)
    {
        var existe = await context.ParametrosActuariaisVersoes.AnyAsync(v => v.Codigo == p.Codigo && v.Versao == p.Versao, ct)
            || context.ParametrosActuariaisVersoes.Local.Any(v => v.Codigo == p.Codigo && v.Versao == p.Versao);
        if (!existe) context.ParametrosActuariaisVersoes.Add(Fotografia(p, motivo));
    }

    private static ParametroActuarialVersao Fotografia(ParametroActuarial p, string motivo) => new()
    {
        ParametroActuarialId = p.Id, Codigo = p.Codigo, Versao = p.Versao, Valor = p.Valor, Unidade = p.Unidade, Estado = p.Estado,
        OrigemTipo = p.OrigemTipo, Origem = p.Origem, Justificacao = p.Justificacao, Metodo = p.Metodo, PeriodoInicio = p.PeriodoInicio,
        PeriodoFim = p.PeriodoFim, IncertezaMin = p.IncertezaMin, IncertezaMax = p.IncertezaMax, ValidoDe = p.ValidoDe, ValidoAte = p.ValidoAte,
        AprovadoPor = p.AprovadoPor, ReferenciaDocumento = p.ReferenciaDocumento, Motivo = motivo, CriadaPor = Por
    };

    private static string NomeBase(string nome)
    {
        var i = nome.LastIndexOf(" · v", StringComparison.Ordinal);
        return i > 0 && int.TryParse(nome[(i + 4)..], out _) ? nome[..i] : nome;
    }
}
