using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ProdutoService(IProdutoSeguroRepository repository) : IProdutoService
{
    public async Task<IReadOnlyList<ProdutoResponse>> ListAsync(CancellationToken ct) =>
        (await repository.ListAsync(ct)).Select(ToResponse).ToList();

    private static ProdutoResponse ToResponse(ProdutoSeguro p) =>
        new(p.Id, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.TaxaPremio, p.MargemPercentual,
            p.ImpostoPercentual, p.CapitalPorHectare, p.PrazoAdesaoDiasAposSementeira, p.Activo,
            p.Fases.OrderBy(f => f.DiaInicio)
                .Select(f => new FaseCoberturaResponse(f.Id, f.Nome, f.DiaInicio, f.DiaFim, f.PesoCapital, f.GatilhoMm, f.SaidaMm))
                .ToList());
}
