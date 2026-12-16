using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

/// <summary>
/// Escolha da fonte de chuva. A elegibilidade deixa de ser "a província tem estação": passa a ser
/// "a lavra tem uma fonte de chuva" (estação dentro do raio, ou célula da grelha de satélite CHIRPS).
/// </summary>
public class FonteChuvaService(IEstacaoMeteorologicaRepository repository, OpcoesCobertura opcoes,
    ILocalObservacaoRepository? locais = null) : IFonteChuvaService
{
    /// <summary>Diferença máxima de coordenadas (graus) para uma estação da apólice ser o mesmo ponto que um local de observação.</summary>
    private const double MesmoPontoGraus = 0.0005;

    public async Task<LocalObservacao?> LocalDeObservacaoAsync(Guid estacaoId, CancellationToken ct)
    {
        if (locais is null) return null;
        var estacao = await repository.GetByIdAsync(estacaoId, ct);
        if (estacao is null) return null;
        // 1. Pelo código (as células da grelha têm o mesmo código nos dois lados); 2. pelas coordenadas (estações).
        if (!string.IsNullOrWhiteSpace(estacao.Codigo) && await locais.GetByCodigoAsync(estacao.Codigo, ct) is { } porCodigo)
            return porCodigo;
        var tipo = estacao.Tipo == TipoFonteChuva.ChirpsGrade ? TipoLocalObservacao.Celula : TipoLocalObservacao.Estacao;
        return (await locais.ListAsync(ct))
            .Where(l => l.Tipo == tipo && l.Estado != EstadoLocalObservacao.Fundida
                        && Math.Abs(l.Latitude - estacao.Latitude) <= MesmoPontoGraus && Math.Abs(l.Longitude - estacao.Longitude) <= MesmoPontoGraus)
            .OrderBy(l => Math.Abs(l.Latitude - estacao.Latitude) + Math.Abs(l.Longitude - estacao.Longitude))
            .FirstOrDefault();
    }

    /// <summary>Ponto da lavra: as coordenadas, ou o centro da província quando faltam (Aproximada = true).</summary>
    public static (double Lat, double Lon, bool Aproximada) PontoDaLavra(Localizacao localizacao)
    {
        if (localizacao.Latitude is { } lat && localizacao.Longitude is { } lon) return (lat, lon, false);
        var info = CatalogoProvincias.Obter(localizacao.Provincia);
        return (info.Latitude, info.Longitude, true);
    }

    /// <summary>O ponto mais próximo de (lat, lon) entre os candidatos, com a distância em km (haversine). Default se não houver.</summary>
    public static (T Estacao, double Km) MaisProxima<T>(double lat, double lon, IEnumerable<T> candidatos, Func<T, (double Lat, double Lon)> ponto) =>
        candidatos.Select(e => (Estacao: e, Km: DistanciaCalculator.Km(lat, lon, ponto(e).Lat, ponto(e).Lon)))
            .OrderBy(x => x.Km)
            .FirstOrDefault();

    public async Task<FonteChuva?> EscolherAsync(Localizacao localizacao, decimal raioMaximoKm, CancellationToken ct)
    {
        // 1. Ponto da lavra: GPS/coordenadas; sem elas, o centro da província (precisão "aproximada").
        var (lat, lon, aproximada) = PontoDaLavra(localizacao);
        var info = CatalogoProvincias.Obter(localizacao.Provincia);

        // 2. Estação mais próxima (de qualquer província: a fronteira não importa à chuva).
        var maisProxima = MaisProxima(lat, lon, await repository.ListEstacoesAsync(ct), e => (e.Latitude, e.Longitude));
        if (maisProxima.Estacao is not null && (decimal)maisProxima.Km <= raioMaximoKm)
            return FonteChuva.DeEstacao(maisProxima.Estacao, Math.Round(maisProxima.Km, 1), aproximada);

        // 3. Senão, a célula da grelha CHIRPS que contém o ponto.
        if (!opcoes.GrelhaChirpsActiva || !CatalogoProvincias.DentroDeAngola(lat, lon))
            return null; // 4. sem fonte → recusa (com motivo) na elegibilidade

        var (codigo, cLat, cLon) = FonteChuva.Celula(lat, lon, opcoes.ResolucaoGrelhaGraus);
        var existente = await repository.GetByCodigoAsync(codigo, ct);
        return new FonteChuva(TipoFonteChuva.ChirpsGrade, existente?.Id, codigo, FonteChuva.NomeCelula(codigo),
            Math.Round(DistanciaCalculator.Km(lat, lon, cLat, cLon), 1), aproximada, localizacao.Provincia,
            info.RegiaoCodigo, false, cLat, cLon);
    }

    public async Task<EstacaoMeteorologica> GarantirAsync(FonteChuva fonte, CancellationToken ct)
    {
        if (fonte.Id is { } id)
            return await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fonte de chuva não encontrada.");
        return await GarantirCelulaAsync(fonte.Codigo, fonte.Provincia, ct);
    }

    public async Task<EstacaoMeteorologica> GarantirCelulaAsync(string id, Provincia? provincia, CancellationToken ct)
    {
        var ponto = FonteChuva.LerCelula(id)
            ?? throw new DomainException("Identificador de célula inválido. Use \"CHIRPS:-14.925:13.475\" ou \"-14.925,13.475\" (latitude, longitude).");
        if (!CatalogoProvincias.DentroDeAngola(ponto.Lat, ponto.Lon))
            throw new DomainException("A célula da grelha está fora de Angola.");
        var (codigo, cLat, cLon) = FonteChuva.Celula(ponto.Lat, ponto.Lon, opcoes.ResolucaoGrelhaGraus);

        var existente = await repository.GetByCodigoAsync(codigo, ct);
        if (existente is not null)
            return existente;

        // Província da célula: a indicada, senão a do ponto de referência mais próximo (aproximado).
        var prov = provincia ?? CatalogoProvincias.Todas
            .OrderBy(p => DistanciaCalculator.Km(cLat, cLon, p.Latitude, p.Longitude)).First().Provincia;
        var celula = new EstacaoMeteorologica
        {
            Nome = FonteChuva.NomeCelula(codigo),
            Codigo = codigo,
            Tipo = TipoFonteChuva.ChirpsGrade,
            Provincia = prov,
            Latitude = cLat,
            Longitude = cLon,
            Fonte = OrigemDados.Simulada // até haver ligação real ao CHIRPS, os dados são simulados
        };
        await repository.AddAsync(celula, ct);
        return celula;
    }
}
