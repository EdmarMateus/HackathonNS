using System.Text.RegularExpressions;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Produtos versionados. Editar = criar uma nova versão (cópia com os novos valores), que passa a ser a única activa
/// da cultura; a anterior fica inactiva. As apólices já emitidas ficam ligadas à versão que contrataram.
/// </summary>
public partial class ProdutoService(
    IProdutoSeguroRepository repository,
    IApoliceRepository apoliceRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork) : IProdutoService
{
    public const decimal HectaresExemplo = 2m;
    public const string CriadoPorSeed = "Sistema (dados de referência)";

    public async Task<IReadOnlyList<ProdutoResponse>> ListAsync(bool incluirInactivas, CancellationToken ct)
    {
        var contagens = await repository.CountApolicesActivasAsync(ct);
        return (await repository.ListAsync(ct))
            .Where(p => incluirInactivas || p.Activo)
            .OrderBy(p => p.Cultura).ThenByDescending(p => p.Versao)
            .Select(p => ToResponse(p, contagens.GetValueOrDefault(p.Id)))
            .ToList();
    }

    public async Task<IReadOnlyList<ProdutoResponse>> ListVersoesAsync(Guid id, CancellationToken ct)
    {
        var produto = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Produto não encontrado.");
        var contagens = await repository.CountApolicesActivasAsync(ct);
        return (await repository.ListVersoesAsync(produto.RaizId, ct))
            .Select(p => ToResponse(p, contagens.GetValueOrDefault(p.Id)))
            .ToList();
    }

    public async Task<SimulacaoImpactoResponse> SimularImpactoAsync(Guid id, ParametrosProdutoRequest request, CancellationToken ct)
    {
        var produto = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Produto não encontrado.");
        var parametros = request.ToModel();
        var erros = ParametrosProdutoValidator.Validar(parametros);
        if (erros.Count > 0)
            return new SimulacaoImpactoResponse(false, erros, null, [], null, "Corrija os erros para ver o impacto. Nada foi gravado.");

        var capitalActual = HectaresExemplo * produto.CapitalPorHectare;
        var capitalProposto = HectaresExemplo * parametros.CapitalPorHectare;
        var premioActual = PremioCalculator.Calcular(capitalActual, produto);
        var premioProposto = PremioCalculator.Calcular(capitalProposto, parametros.TaxaPremio, parametros.MargemPercentual, parametros.ImpostoPercentual);
        var exemplo = new PremioExemploResponse(HectaresExemplo, capitalActual, Valores(premioActual), Valores(premioProposto), capitalProposto);

        // Apólices de todas as versões deste produto, com a chuva real observada na estação de cada uma.
        var versoes = await repository.ListVersoesAsync(produto.RaizId, ct);
        var apolices = await apoliceRepository.ListAvaliaveisByProdutosAsync(versoes.Select(v => v.Id).ToList(), ct);
        var fasesActuais = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        var fasesPropostas = ImpactoParametrosCalculator.ParaFases(parametros.Fases);
        var ultimoDia = Math.Max(fasesActuais.Max(f => f.DiaFim), fasesPropostas.Max(f => f.DiaFim));

        var impactos = new List<ImpactoApoliceResponse>();
        foreach (var (apolice, agricultor) in apolices)
        {
            if (apolice.EstacaoId is null)
                continue;
            var leituras = (await observacaoRepository.ListAsync(apolice.EstacaoId.Value, apolice.DataSementeira,
                    apolice.DataSementeira.AddDays(ultimoDia), ct))
                .Select(l => (l.Data, l.Milimetros)).ToList();

            var r = ImpactoParametrosCalculator.Comparar(fasesActuais, produto.MinimoCoberturaDadosPercentual,
                fasesPropostas, parametros.MinimoCoberturaDadosPercentual, apolice.Capital, apolice.DataSementeira, leituras, clock.Hoje);

            var acumulados = r.Proposto.Fases.Select((fp, i) =>
            {
                var fa = i < r.Actual.Fases.Count ? r.Actual.Fases[i] : null;
                return new AcumuladoFaseResponse(fasesPropostas[i].Nome, fp.AcumuladoMm, fp.DiasComDados, fp.DiasJanela,
                    fa?.Estado.GetDescription() ?? "—", fp.Estado.GetDescription());
            }).ToList();

            impactos.Add(new ImpactoApoliceResponse(apolice.Id, apolice.Numero, agricultor, apolice.Estado.GetDescription(),
                acumulados, r.ValorActual, r.ValorProposto, r.ValorProposto - r.ValorActual));
        }

        var totalActual = impactos.Sum(i => i.ValorActual);
        var totalProposto = impactos.Sum(i => i.ValorProposto);
        return new SimulacaoImpactoResponse(true, [], exemplo, impactos,
            new ResumoImpactoResponse(impactos.Count, totalActual, totalProposto, totalProposto - totalActual),
            "Simulação: nada foi gravado. As apólices existentes mantêm as condições da versão que contrataram; " +
            "os novos parâmetros só se aplicam a novas adesões. Os valores usam a chuva real já recebida e só contam fases " +
            "já decididas (fases abertas ou suspensas valem 0 nos dois lados). O capital de cada apólice não muda.");
    }

    public async Task<ProdutoResponse> CriarVersaoAsync(Guid id, NovaVersaoProdutoRequest request, CancellationToken ct)
    {
        var produto = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Produto não encontrado.");
        var motivo = request.Motivo?.Trim() ?? string.Empty;
        var parametros = request.ToModel();

        var erros = ParametrosProdutoValidator.Validar(parametros).ToList();
        if (motivo.Length < 5)
            erros.Add("Explique o motivo da alteração (pelo menos 5 caracteres).");
        else if (motivo.Length > 500)
            erros.Add("O motivo tem no máximo 500 caracteres.");
        if (erros.Count > 0)
            throw new DomainException(string.Join(" ", erros));

        var versoes = await repository.ListVersoesAsync(produto.RaizId, ct);
        if (!produto.Activo)
        {
            var activa = versoes.FirstOrDefault(v => v.Activo);
            throw new DomainException(
                $"Só se cria uma nova versão a partir da versão activa{(activa is null ? "" : $" (v{activa.Versao})")}. Esta é a v{produto.Versao}, já substituída.");
        }

        var novaVersao = versoes.Max(v => v.Versao) + 1;
        var nova = new ProdutoSeguro
        {
            Nome = $"{NomeBase(produto.Nome)} · v{novaVersao}",
            Cultura = produto.Cultura,
            TaxaPremio = parametros.TaxaPremio,
            MargemPercentual = parametros.MargemPercentual,
            ImpostoPercentual = parametros.ImpostoPercentual,
            CapitalPorHectare = parametros.CapitalPorHectare,
            PrazoAdesaoDiasAposSementeira = parametros.PrazoAdesaoDiasAposSementeira,
            MinimoCoberturaDadosPercentual = parametros.MinimoCoberturaDadosPercentual,
            LimiteAutorizacaoAutomatica = parametros.LimiteAutorizacaoAutomatica,
            Activo = true,
            Versao = novaVersao,
            ProdutoRaizId = produto.RaizId,
            MotivoAlteracao = motivo,
            CriadoPor = actor.Nome,
            CreatedAt = clock.AgoraUtc,
            Fases = ImpactoParametrosCalculator.ParaFases(parametros.Fases)
        };

        // Inactivar a anterior e gravar antes de inserir a nova: o índice único "uma activa por cultura" não deixa ter duas.
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var anterior = await repository.GetForUpdateAsync(produto.Id, ct) ?? throw new NotFoundException("Produto não encontrado.");
            anterior.Activo = false;
            anterior.ProdutoRaizId ??= anterior.Id;
            await unitOfWork.SaveChangesAsync(ct);

            await repository.AddAsync(nova, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.PublicarVersaoProduto, EntidadesAuditoria.Produto, nova.Id,
                $"{nova.Nome} publicada (substitui a v{produto.Versao}). Motivo: {motivo}. {Diferencas(produto, nova)}", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);

        return ToResponse(nova, 0);
    }

    internal static ProdutoResponse ToResponse(ProdutoSeguro p, int apolicesEmVigor) =>
        new(p.Id, p.RaizId, p.Versao, p.Activo, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.TaxaPremio, p.MargemPercentual,
            p.ImpostoPercentual, p.CapitalPorHectare, p.PrazoAdesaoDiasAposSementeira, p.MinimoCoberturaDadosPercentual,
            p.LimiteAutorizacaoAutomatica, p.MotivoAlteracao, p.CriadoPor ?? CriadoPorSeed, p.CreatedAt, apolicesEmVigor,
            p.Fases.OrderBy(f => f.DiaInicio)
                .Select(f => new FaseCoberturaResponse(f.Id, f.Nome, f.DiaInicio, f.DiaFim, f.PesoCapital, f.GatilhoMm, f.SaidaMm))
                .ToList());

    private static ValoresPremioResponse Valores(ResultadoPremio r) => new(r.Puro, r.Margem, r.Imposto, r.Total);

    private static string NomeBase(string nome) => SufixoVersao().Replace(nome, string.Empty).Trim();

    /// <summary>Resumo legível do que mudou, para a auditoria.</summary>
    private static string Diferencas(ProdutoSeguro antes, ProdutoSeguro depois)
    {
        var mudancas = new List<string>();
        void Comparar(string nome, decimal a, decimal b) { if (a != b) mudancas.Add($"{nome} {a:0.####} → {b:0.####}"); }
        Comparar("taxa", antes.TaxaPremio, depois.TaxaPremio);
        Comparar("margem", antes.MargemPercentual, depois.MargemPercentual);
        Comparar("imposto", antes.ImpostoPercentual, depois.ImpostoPercentual);
        Comparar("capital/ha", antes.CapitalPorHectare, depois.CapitalPorHectare);
        Comparar("prazo de adesão", antes.PrazoAdesaoDiasAposSementeira, depois.PrazoAdesaoDiasAposSementeira);
        Comparar("mínimo de dados", antes.MinimoCoberturaDadosPercentual, depois.MinimoCoberturaDadosPercentual);
        Comparar("limite de autorização", antes.LimiteAutorizacaoAutomatica, depois.LimiteAutorizacaoAutomatica);
        var fa = antes.Fases.OrderBy(f => f.DiaInicio).ToList();
        var fd = depois.Fases.OrderBy(f => f.DiaInicio).ToList();
        if (fa.Count != fd.Count)
            mudancas.Add($"fases {fa.Count} → {fd.Count}");
        for (var i = 0; i < Math.Min(fa.Count, fd.Count); i++)
        {
            var n = fd[i].Nome;
            Comparar($"{n}: gatilho", fa[i].GatilhoMm, fd[i].GatilhoMm);
            Comparar($"{n}: saída", fa[i].SaidaMm, fd[i].SaidaMm);
            Comparar($"{n}: peso", fa[i].PesoCapital, fd[i].PesoCapital);
            if (fa[i].DiaInicio != fd[i].DiaInicio || fa[i].DiaFim != fd[i].DiaFim)
                mudancas.Add($"{n}: dias {fa[i].DiaInicio}–{fa[i].DiaFim} → {fd[i].DiaInicio}–{fd[i].DiaFim}");
        }
        return mudancas.Count == 0 ? "Sem alteração de valores." : "Alterações: " + string.Join("; ", mudancas) + ".";
    }

    [GeneratedRegex(@"\s*·\s*v\d+$")]
    private static partial Regex SufixoVersao();
}
