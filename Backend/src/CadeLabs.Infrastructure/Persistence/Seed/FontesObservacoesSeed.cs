using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Fontes de chuva, locais de observação e atribuições por província. Idempotente: só insere o que falta (por código).
/// Trocar a fonte principal é mudar dados: activar o INAMET (PUT /api/v1/fontes/{id}/estado) passa-o à frente do CHIRPS,
/// porque tem prioridade 1 como Principal em todas as províncias.
/// </summary>
public static class FontesObservacoesSeed
{
    public const string Inamet = "INAMET";
    public const string Chirps = "CHIRPS";
    public const string Era5Land = "ERA5LAND";
    public const string Imerg = "IMERG";
    public const string Tamsat = "TAMSAT";
    public const string Simulada = "SIMULADA";

    public static IReadOnlyList<FonteDados> Fontes =>
    [
        new()
        {
            Codigo = Inamet, Nome = "Estações INAMET", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Principal,
            Estado = EstadoFonte.Provisoria, Activa = false, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = "Dados do INAMET mediante acordo (a formalizar).", CustoNota = "A negociar com o INAMET.",
            Justificacao = "Fonte oficial e medida no terreno: é a principal declarada. Inactiva até haver séries recebidas; " +
                           "o erro dos dados (viés, erro absoluto médio, RMSE, correlação) mede-se quando houver série."
        },
        new()
        {
            Codigo = Chirps, Nome = "CHIRPS v3", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Principal,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = "Dados abertos do Climate Hazards Center (UCSB); confirmar os termos de citação.", CustoNota = "Sem custo de licença.",
            Justificacao = "Principal de trabalho enquanto não há séries INAMET: cobre todo o país (grelha de 0,05°). " +
                           "Provisória: falta medir o erro contra estações por região."
        },
        new()
        {
            Codigo = Era5Land, Nome = "ERA5-Land", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = "Copernicus (C3S); citar a fonte.", CustoNota = "Sem custo de licença.",
            Justificacao = "Reanálise (chuva modelada, não medida): confirma a principal e substitui-a quando falta (contingência)."
        },
        new()
        {
            Codigo = Imerg, Nome = "GPM IMERG V07", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = "NASA, dados abertos.", CustoNota = "Sem custo de licença.",
            Justificacao = "Opcional: segunda opinião por satélite. Em sombra até haver comparação medida."
        },
        new()
        {
            Codigo = Tamsat, Nome = "TAMSAT v3.1", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = "Universidade de Reading, dados abertos.", CustoNota = "Sem custo de licença.",
            Justificacao = "Opcional: calibrada para África. Em sombra até haver comparação medida."
        },
        new()
        {
            Codigo = Simulada, Nome = "Fonte simulada (demonstração)", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = null, CustoNota = null,
            Justificacao = "Cenários de demonstração. Nunca decide pagamentos e não tem atribuições."
        }
    ];

    /// <summary>Por cada província: (fonte, papel, prioridade). A ordem define quem serve primeiro.</summary>
    public static readonly (string Fonte, PapelFonte Papel, int Prioridade)[] AtribuicoesPorProvincia =
    [
        (Inamet, PapelFonte.Principal, 1),
        (Chirps, PapelFonte.Principal, 2),
        (Era5Land, PapelFonte.Confirmacao, 1),
        (Imerg, PapelFonte.Confirmacao, 2),
        (Tamsat, PapelFonte.Confirmacao, 3),
        (Era5Land, PapelFonte.Contingencia, 1)
    ];

    /// <summary>Estações de exemplo (nome INAMET da cidade; os códigos oficiais chegam com a lista do INAMET).</summary>
    private static readonly (string Codigo, double Lat, double Lon)[] Estacoes =
    [
        ("INAMET-LUBANGO", -14.9177, 13.4925),
        ("INAMET-HUAMBO", -12.7761, 15.7392),
        ("INAMET-BENGUELA", -12.5763, 13.4055),
        ("INAMET-SUMBE", -11.2061, 13.8437),
        ("INAMET-MALANJE", -9.5402, 16.3410)
    ];

    /// <summary>Região R1–R7 do catálogo de províncias ([A CONFIRMAR] com o INAMET).</summary>
    public static RegiaoClimatica Regiao(Provincia p) => (RegiaoClimatica)int.Parse(CatalogoProvincias.Obter(p).RegiaoCodigo[1..]);

    public static async Task SeedAsync(AppDbContext context, double resolucaoGrelhaGraus, CancellationToken ct)
    {
        var codigos = await context.FontesDados.Select(f => f.Codigo).ToListAsync(ct);
        foreach (var f in Fontes.Where(f => !codigos.Contains(f.Codigo)))
            context.FontesDados.Add(f);
        await context.SaveChangesAsync(ct);

        var fontes = await context.FontesDados.ToDictionaryAsync(f => f.Codigo, f => f.Id, ct);
        var existentes = await context.AtribuicoesFonte.Select(a => new { a.Provincia, a.FonteDadosId, a.Papel }).ToListAsync(ct);
        foreach (var p in CatalogoProvincias.Todas)
        foreach (var (fonte, papel, prioridade) in AtribuicoesPorProvincia)
        {
            var fonteId = fontes[fonte];
            if (existentes.Any(e => e.Provincia == p.Provincia && e.FonteDadosId == fonteId && e.Papel == papel)) continue;
            context.AtribuicoesFonte.Add(new AtribuicaoFonte
            {
                Provincia = p.Provincia,
                RegiaoClimatica = Regiao(p.Provincia),
                FonteDadosId = fonteId,
                Papel = papel,
                Prioridade = prioridade,
                RegiaoValidada = false
            });
        }

        var locais = await context.LocaisObservacao.Select(l => l.Codigo).ToListAsync(ct);
        foreach (var (codigo, lat, lon) in Estacoes.Where(e => !locais.Contains(e.Codigo)))
            context.LocaisObservacao.Add(new LocalObservacao { Tipo = TipoLocalObservacao.Estacao, Codigo = codigo, Latitude = lat, Longitude = lon });
        // Uma célula da grelha no ponto de referência de cada capital de província.
        foreach (var p in CatalogoProvincias.Todas)
        {
            var (codigo, cLat, cLon) = FonteChuva.Celula(p.Latitude, p.Longitude, resolucaoGrelhaGraus);
            if (locais.Contains(codigo)) continue;
            locais.Add(codigo);
            context.LocaisObservacao.Add(new LocalObservacao { Tipo = TipoLocalObservacao.Celula, Codigo = codigo, Latitude = cLat, Longitude = cLon });
        }

        await context.SaveChangesAsync(ct);
    }
}
