using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Catalogos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Dados de referência do motor paramétrico. Idempotente: só insere o que ainda não existe (por nome).
/// </summary>
public class DadosReferenciaSeeder(AppDbContext context, OpcoesCobertura opcoes, ILogger<DadosReferenciaSeeder>? logger = null) : IDadosReferenciaSeeder
{
    public const string NomeProdutoMilho = DadosReferencia.NomeProdutoMilho;
    public const string NomeEstacaoLubango = DadosReferencia.NomeEstacaoLubango;
    public const string NomeProdutoExcessoMilho = DadosReferencia.NomeProdutoExcessoMilho;

    private static readonly (string Nome, Provincia Provincia, double Lat, double Lon)[] Estacoes =
    [
        (NomeEstacaoLubango, Provincia.Huila, -14.9177, 13.4925),
        ("INAMET Huambo", Provincia.Huambo, -12.7761, 15.7392),
        ("INAMET Benguela", Provincia.Benguela, -12.5763, 13.4055),
        ("INAMET Sumbe", Provincia.CuanzaSul, -11.2061, 13.8437),
        ("INAMET Malanje", Provincia.Malanje, -9.5402, 16.3410)
    ];

    private static FaseCobertura F(string nome, int ini, int fim, decimal peso, decimal g, decimal s, TipoIndice indice = TipoIndice.AcumuladaMm) =>
        new() { Nome = nome, DiaInicio = ini, DiaFim = fim, PesoCapital = peso, GatilhoMm = g, SaidaMm = s, Indice = indice };

    private static ProdutoSeguro Exemplo(string nome, Cultura cultura, decimal capitalHa, params FaseCobertura[] fases) => new()
    {
        Nome = nome,
        Cultura = cultura,
        TaxaPremio = 0.045m,
        MargemPercentual = 0.28m,
        ImpostoPercentual = 0.03m,
        CapitalPorHectare = capitalHa,
        PrazoAdesaoDiasAposSementeira = 15,
        Activo = true,
        MotivoAlteracao = "[DEMO] Parâmetros de exemplo, a confirmar com INAMET/NOSSA.",
        CriadoPor = "Sistema (dados de exemplo)",
        Fases = [.. fases]
    };

    /// <summary>Um produto [DEMO] por cultura de exemplo. O feijão usa o índice CDD na floração (dias secos seguidos).</summary>
    public static IReadOnlyList<ProdutoSeguro> ProdutosExemplo =>
    [
        Exemplo("[DEMO] Seguro Mandioca", Cultura.Mandioca, 200_000m,
            F("Fase 1 · Enraizamento", 0, 59, 0.50m, 100m, 40m), F("Fase 2 · Crescimento", 60, 119, 0.50m, 150m, 60m)),
        Exemplo("[DEMO] Seguro Feijão", Cultura.Feijao, 180_000m,
            F("Fase 1 · Estabelecimento", 0, 24, 0.40m, 50m, 15m), F("Fase 2 · Floração (dias secos)", 25, 54, 0.60m, 10m, 20m, TipoIndice.Cdd)),
        Exemplo("[DEMO] Seguro Massambala", Cultura.Massambala, 150_000m,
            F("Fase 1 · Estabelecimento", 0, 29, 0.40m, 50m, 15m), F("Fase 2 · Floração", 30, 64, 0.60m, 70m, 25m)),
        Exemplo("[DEMO] Seguro Batata-doce", Cultura.BatataDoce, 220_000m,
            F("Fase 1 · Estabelecimento", 0, 29, 0.50m, 60m, 20m), F("Fase 2 · Tuberização", 30, 74, 0.50m, 90m, 30m)),
        Exemplo("[DEMO] Seguro Amendoim", Cultura.Amendoim, 200_000m,
            F("Fase 1 · Estabelecimento", 0, 29, 0.40m, 55m, 20m), F("Fase 2 · Floração", 30, 69, 0.60m, 85m, 30m)),
        Exemplo("[DEMO] Seguro Arroz de sequeiro", Cultura.Arroz, 300_000m,
            F("Fase 1 · Estabelecimento", 0, 29, 0.40m, 120m, 50m), F("Fase 2 · Floração", 30, 74, 0.60m, 180m, 70m))
    ];

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await context.ProdutosSeguro.AnyAsync(p => p.Nome == NomeProdutoMilho, ct))
        {
            context.ProdutosSeguro.Add(new ProdutoSeguro
            {
                Nome = NomeProdutoMilho,
                Cultura = Cultura.Milho,
                TaxaPremio = 0.042m,
                MargemPercentual = 0.28m,
                ImpostoPercentual = 0.03m,
                CapitalPorHectare = 250_000m,
                PrazoAdesaoDiasAposSementeira = 15,
                Activo = true,
                Fases =
                [
                    new FaseCobertura { Nome = "Fase 1 · Estabelecimento", DiaInicio = 0, DiaFim = 29, PesoCapital = 0.40m, GatilhoMm = 60m, SaidaMm = 20m },
                    new FaseCobertura { Nome = "Fase 2 · Floração", DiaInicio = 30, DiaFim = 59, PesoCapital = 0.60m, GatilhoMm = 90m, SaidaMm = 30m }
                ]
            });
        }

        var existentes = await context.EstacoesMeteorologicas.Select(e => e.Nome).ToListAsync(ct);
        foreach (var (nome, provincia, lat, lon) in Estacoes.Where(e => !existentes.Contains(e.Nome)))
        {
            context.EstacoesMeteorologicas.Add(new EstacaoMeteorologica
            {
                Nome = nome,
                Provincia = provincia,
                Latitude = lat,
                Longitude = lon,
                Fonte = OrigemDados.Inamet
            });
        }

        // [DEMO] Pelo menos uma estação de exemplo por província, no ponto de referência da capital.
        // NÃO são estações reais: a lista real é carregada com POST /api/v1/estacoes/importar (docs/estacoes-template.csv).
        var provinciasComEstacao = await context.EstacoesMeteorologicas
            .Where(e => e.Tipo == TipoFonteChuva.Estacao).Select(e => e.Provincia).Distinct().ToListAsync(ct);
        provinciasComEstacao.AddRange(Estacoes.Select(e => e.Provincia));
        foreach (var p in CatalogoProvincias.Todas.Where(p => !provinciasComEstacao.Contains(p.Provincia)))
        {
            var nome = $"[DEMO] Estação de exemplo · {p.Capital}";
            if (existentes.Contains(nome)) continue;
            context.EstacoesMeteorologicas.Add(new EstacaoMeteorologica
            {
                Nome = nome,
                Codigo = $"DEMO-{p.Provincia.ToString().ToUpperInvariant()}",
                Provincia = p.Provincia,
                Latitude = p.Latitude,
                Longitude = p.Longitude,
                Fonte = OrigemDados.Simulada,
                Tipo = TipoFonteChuva.Estacao,
                Demo = true
            });
        }

        // [DEMO] Produtos de exemplo para outras culturas. Fases e limiares são EXEMPLOS (a confirmar com INAMET/NOSSA):
        // não são calendários oficiais. Só se criam se a cultura ainda não tiver nenhuma versão activa.
        var activas = await context.ProdutosSeguro.Where(p => p.Activo).Select(p => p.Cultura).Distinct().ToListAsync(ct);
        var nomes = await context.ProdutosSeguro.Select(p => p.Nome).ToListAsync(ct);
        foreach (var exemplo in ProdutosExemplo.Where(e => !activas.Contains(e.Cultura) && !nomes.Contains(e.Nome)))
            context.ProdutosSeguro.Add(exemplo);

        await context.SaveChangesAsync(ct);

        await FontesObservacoesSeed.SeedAsync(context, opcoes.ResolucaoGrelhaGraus, ct);
        await ParametrosActuariaisSeed.SeedAsync(context, ct);

        // [DEMO] Excesso de chuva, milho, Huíla (região R6), campanha 2026/2027. Sem fases: a regra do evento é o gatilho e a saída
        // em % da normal (parâmetros EXCESSO_*, escopo Produto, Ilustrativos). Só se pede pelo id (a cotação por cultura escolhe a seca).
        var excesso = await context.ProdutosSeguro.FirstOrDefaultAsync(p => p.Nome == NomeProdutoExcessoMilho, ct);
        if (excesso is null)
        {
            excesso = new ProdutoSeguro
            {
                Nome = NomeProdutoExcessoMilho,
                Cultura = Cultura.Milho,
                Risco = RiscoCoberto.ExcessoChuva,
                Campanha = "2026/2027",
                RegiaoCodigo = CatalogoProvincias.Obter(Provincia.Huila).RegiaoCodigo,
                TaxaPremio = 0.035m,
                MargemPercentual = 0.28m,
                ImpostoPercentual = 0.03m,
                CapitalPorHectare = 250_000m,
                PrazoAdesaoDiasAposSementeira = 15,
                Activo = true,
                MotivoAlteracao = "[DEMO] Parâmetros ilustrativos de excesso de chuva, a confirmar com INAMET/NOSSA.",
                CriadoPor = "Sistema (dados de exemplo)"
            };
            context.ProdutosSeguro.Add(excesso);
            await context.SaveChangesAsync(ct);
        }
        await ParametrosActuariaisSeed.SeedExcessoAsync(context, excesso.Id, ct);
        await PremioNiveisSeed.SeedAsync(context, DateTime.UtcNow, ct);
        await PacotesSeed.SeedAsync(context, ct);
        // Zonas (províncias) e limites: ficheiros em dados/, lidos em tempo de execução.
        var pasta = ZonasGeograficasSeed.LocalizarPasta(opcoes.PastaDados);
        foreach (var aviso in await ZonasGeograficasSeed.SeedAsync(context, pasta, ct))
            logger?.LogWarning("Zonas geográficas: {Aviso}", aviso);
    }
}
