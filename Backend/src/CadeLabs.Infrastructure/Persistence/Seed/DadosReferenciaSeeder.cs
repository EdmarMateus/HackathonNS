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

    private static readonly (string Nome, Provincia Provincia, double Lat, double Lon)[] Estacoes =
    [
        (NomeEstacaoLubango, Provincia.Huila, -14.9177, 13.4925),
        ("INAMET Huambo", Provincia.Huambo, -12.7761, 15.7392),
        ("INAMET Benguela", Provincia.Benguela, -12.5763, 13.4055),
        ("INAMET Sumbe", Provincia.CuanzaSul, -11.2061, 13.8437),
        ("INAMET Malanje", Provincia.Malanje, -9.5402, 16.3410)
    ];

    /// <summary>
    /// O que o seguro precisa em qualquer base: um produto por cultura, as fontes e os parâmetros. Só acrescenta o que falta. Corre em
    /// todos os arranques, mesmo com Database:ApplyMigrationsOnStartup desligado; sem isto o feijão e a batata-doce ficavam sem parâmetros.
    /// </summary>
    public async Task SeedEssencialAsync(CancellationToken ct = default)
    {
        await ProdutosAsync(ct);
        await context.SaveChangesAsync(ct);
        await FontesObservacoesSeed.SeedAsync(context, opcoes.ResolucaoGrelhaGraus, ct);
        await ParametrosActuariaisSeed.SeedAsync(context, ct);
    }

    private async Task ProdutosAsync(CancellationToken ct)
    {
        // Um produto por cultura do piloto: a mesma tabela e o mesmo cálculo; mudam o período e o custo de produção (parâmetros).
        var produtos = await context.ProdutosSeguro.Select(p => p.Nome).ToListAsync(ct);
        foreach (var (nome, cultura) in new[] { (NomeProdutoMilho, Cultura.Milho), (DadosReferencia.NomeProdutoFeijao, Cultura.Feijao), (DadosReferencia.NomeProdutoBatataDoce, Cultura.BatataDoce) })
            if (!produtos.Contains(nome))
                context.ProdutosSeguro.Add(new ProdutoSeguro { Nome = nome, Cultura = cultura, Risco = RiscoCoberto.SecaEExcesso, Activo = true });
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await ProdutosAsync(ct);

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
        // NÃO são estações reais: as do INAMET entram no arranque a partir de data/INAMET (InametSeeder).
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

        await context.SaveChangesAsync(ct);

        await FontesObservacoesSeed.SeedAsync(context, opcoes.ResolucaoGrelhaGraus, ct);
        await ParametrosActuariaisSeed.SeedAsync(context, ct);

        await ArquivoModeloAnteriorSeed.SeedAsync(context, ct);
        // Zonas (províncias) e limites: ficheiros em dados/, lidos em tempo de execução.
        var pasta = ZonasGeograficasSeed.LocalizarPasta(opcoes.PastaDados);
        foreach (var aviso in await ZonasGeograficasSeed.SeedAsync(context, pasta, ct))
            logger?.LogWarning("Zonas geográficas: {Aviso}", aviso);
    }
}
