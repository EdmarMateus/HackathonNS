using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class AcompanhamentoService(
    IApoliceRepository apoliceRepository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IAvaliacaoFaseRepository avaliacaoRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IClock clock) : IAcompanhamentoService
{
    public async Task<AcompanhamentoResponse> GetAsync(Guid apoliceId, CancellationToken ct)
    {
        var apolice = await apoliceRepository.GetByIdAsync(apoliceId, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");

        var estacao = apolice.EstacaoId is null ? null : await estacaoRepository.GetByIdAsync(apolice.EstacaoId.Value, ct);
        var produto = apolice.ProdutoId is null ? null : await produtoRepository.GetByIdAsync(apolice.ProdutoId.Value, ct);

        var fases = new List<AvaliacaoFaseResponse>();
        if (apolice.Estado != EstadoApolice.Recusada && produto is not null && estacao is not null && produto.Fases.Count > 0)
        {
            var s = apolice.DataSementeira;
            var ordenadas = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
            var leituras = await observacaoRepository.ListAsync(
                estacao.Id, s.AddDays(ordenadas.Min(f => f.DiaInicio)), s.AddDays(ordenadas.Max(f => f.DiaFim)), ct);
            var avaliacoes = await avaliacaoRepository.ListByApoliceAsync(apolice.Id, ct);

            foreach (var fase in ordenadas)
            {
                var avaliacao = avaliacoes.FirstOrDefault(a => a.FaseId == fase.Id);
                fases.Add(avaliacao is not null
                    ? AvaliacaoFaseMapper.ToResponse(fase, avaliacao, s, apolice.Capital, leituras)
                    : AvaliacaoFaseMapper.ToResponse(fase,
                        IndiceChuvaCalculator.Avaliar(fase, apolice.Capital, s, leituras.Select(l => (l.Data, l.Milimetros)), clock.Hoje, estacao.Nome),
                        leituras));
            }
        }

        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);

        return new AcompanhamentoResponse(
            ApoliceMapper.ToResponse(apolice, clock),
            estacao is null ? null : EstacaoService.ToResponse(estacao),
            fases,
            indemnizacao is null ? null : ToResponse(indemnizacao));
    }

    private static IndemnizacaoResponse ToResponse(Indemnizacao i) =>
        new(i.Id, i.ValorCalculado, i.Estado, i.Estado.GetDescription(), i.Explicacao, i.CalculadaEm);
}
