using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Dados de referência do motor paramétrico. Idempotente: só insere o que ainda não existe (por nome).
/// </summary>
public class DadosReferenciaSeeder(AppDbContext context) : IDadosReferenciaSeeder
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
                Fonte = FonteDados.Inamet
            });
        }

        await context.SaveChangesAsync(ct);
    }
}
