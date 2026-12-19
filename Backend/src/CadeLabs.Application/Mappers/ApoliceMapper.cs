using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Mappers;

public static class ApoliceMapper
{
    /// <summary>Datas de adesão e activação devolvidas como datas de Luanda.</summary>
    public static ApoliceResponse ToResponse(Apolice a, IClock clock) =>
        new(a.Id, a.Numero, a.ParcelaId, a.ProdutoId, a.EstacaoId, a.Capital, a.DataSementeira,
            a.Estado, a.Estado.GetDescription(), a.MotivoRecusa,
            a.PremioPuro, a.Margem, a.Imposto, a.PremioTotal,
            clock.ParaDataLuanda(a.DataAdesao),
            a.DataActivacao is null ? null : clock.ParaDataLuanda(a.DataActivacao.Value),
            a.ParcelaCulturaId, a.Cultura, a.Cultura?.GetDescription(),
            a.FonteTipo is null ? (a.EstacaoId is null ? null : "ESTACAO") : FonteChuvaMapper.Codigo(a.FonteTipo.Value),
            a.DistanciaFonteKm, a.LocalizacaoAproximada, a.RegiaoCodigo)
        { Avisos = Parametros.SnapshotRegras.Ler(a.SnapshotRegrasJson).Avisos(), Referencia = a.Referencia, Condicoes = Subscricao.CondicoesApolice.Ler(a.CondicoesJson) };
}
