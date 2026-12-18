using System.Text.RegularExpressions;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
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
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null) : IProdutoService
{
    /// <summary>
    /// Regista as versões dos parâmetros do prémio usadas pela versão publicada. Sem motivo por parâmetro, vale o motivo da
    /// publicação para cada parâmetro Ilustrativo ou Provisório (decisão da noite, docs/PENDENCIAS.md).
    /// </summary>
    private async Task<IReadOnlyList<string>> RegistarParametrosAsync(Guid produtoId, NovaVersaoProdutoRequest request, string motivo, CancellationToken ct)
    {
        if (parametrosActuariais is null) return [];
        var usados = await parametrosActuariais.EmVigorAsync(Parametros.CodigosParametros.Premio, ct);
        var motivos = usados.ToDictionary(p => p.Codigo,
            p => request.MotivosParametros?.GetValueOrDefault(p.Codigo) is { Length: > 0 } m ? m : motivo, StringComparer.OrdinalIgnoreCase);
        return await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Produto, produtoId, usados, motivos, ct);
    }

    public const decimal HectaresExemplo = 2m;
    public const string CriadoPorSeed = "Sistema (dados de referência)";

    public async Task<IReadOnlyList<ProdutoResponse>> ListAsync(bool incluirInactivas, CancellationToken ct)
    {
        var contagens = await repository.CountApolicesActivasAsync(ct);
        return (await repository.ListAsync(ct))
            .Where(p => CatalogoCulturas.Suportada(p.Cultura) && (incluirInactivas || p.Activo))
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

        var regiaoPedida = request.RegiaoCodigo?.Trim().ToUpperInvariant() ?? produto.RegiaoCodigo;
        if (regiaoPedida != "" && CatalogoRegioes.Obter(regiaoPedida) is null)
            throw new DomainException($"Região desconhecida: {regiaoPedida}. Use R1 a R7 (ou vazio para todas).");
        if (regiaoPedida != produto.RegiaoCodigo)
            return await CriarProdutoRegionalAsync(produto, parametros, regiaoPedida, motivo, request, ct);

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
            RaioMaximoEstacaoKm = parametros.RaioMaximoEstacaoKm ?? produto.RaioMaximoEstacaoKm,
            Risco = produto.Risco,
            Campanha = produto.Campanha,
            RegiaoCodigo = produto.RegiaoCodigo,
            Activo = true,
            Versao = novaVersao,
            ProdutoRaizId = produto.RaizId,
            MotivoAlteracao = motivo,
            CriadoPor = actor.Nome,
            CreatedAt = clock.AgoraUtc,
            Fases = ImpactoParametrosCalculator.ParaFases(parametros.Fases)
        };

        IReadOnlyList<string> avisos = [];
        // Inactivar a anterior e gravar antes de inserir a nova: o índice único "uma activa por cultura" não deixa ter duas.
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var anterior = await repository.GetForUpdateAsync(produto.Id, ct) ?? throw new NotFoundException("Produto não encontrado.");
            anterior.Activo = false;
            anterior.ProdutoRaizId ??= anterior.Id;
            await unitOfWork.SaveChangesAsync(ct);

            await repository.AddAsync(nova, ct);
            avisos = await RegistarParametrosAsync(nova.Id, request, motivo, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.PublicarVersaoProduto, EntidadesAuditoria.Produto, nova.Id,
                $"{nova.Nome} publicada (substitui a v{produto.Versao}). Motivo: {motivo}. {Diferencas(produto, nova)}", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);

        return ToResponse(nova, 0) with { Avisos = avisos };
    }

    /// <summary>
    /// Primeira versão de um produto só para uma região (ex.: o Sudoeste chove muito menos, um gatilho nacional fixo não serve).
    /// Não inactiva o nacional: nas outras regiões continua a valer.
    /// </summary>
    private async Task<ProdutoResponse> CriarProdutoRegionalAsync(ProdutoSeguro origem, ParametrosProduto parametros, string regiao,
        string motivo, NovaVersaoProdutoRequest request, CancellationToken ct)
    {
        if (regiao == "")
            throw new DomainException("Para mudar o produto nacional, publique a partir da versão nacional activa.");
        var existente = await repository.GetActiveByCulturaRegiaoAsync(origem.Cultura, regiao, ct);
        if (existente is not null && existente.RegiaoCodigo == regiao)
            throw new DomainException($"Já existe uma versão activa para a região {regiao} (v{existente.Versao}). Publique a partir dela.");

        var r = CatalogoRegioes.Obter(regiao)!;
        var nova = new ProdutoSeguro
        {
            Nome = $"{NomeBase(origem.Nome)} · {r.Nome}",
            Cultura = origem.Cultura,
            TaxaPremio = parametros.TaxaPremio,
            MargemPercentual = parametros.MargemPercentual,
            ImpostoPercentual = parametros.ImpostoPercentual,
            CapitalPorHectare = parametros.CapitalPorHectare,
            PrazoAdesaoDiasAposSementeira = parametros.PrazoAdesaoDiasAposSementeira,
            MinimoCoberturaDadosPercentual = parametros.MinimoCoberturaDadosPercentual,
            LimiteAutorizacaoAutomatica = parametros.LimiteAutorizacaoAutomatica,
            RaioMaximoEstacaoKm = parametros.RaioMaximoEstacaoKm ?? origem.RaioMaximoEstacaoKm,
            Risco = origem.Risco,
            Campanha = origem.Campanha,
            RegiaoCodigo = regiao,
            Activo = true,
            Versao = 1,
            MotivoAlteracao = motivo,
            CriadoPor = actor.Nome,
            CreatedAt = clock.AgoraUtc,
            Fases = ImpactoParametrosCalculator.ParaFases(parametros.Fases)
        };
        await repository.AddAsync(nova, ct);
        var avisos = await RegistarParametrosAsync(nova.Id, request, motivo, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.PublicarVersaoProduto, EntidadesAuditoria.Produto, nova.Id,
            $"{nova.Nome} publicada só para a região {r.Codigo} {r.Nome} (a partir de {origem.Nome}). Motivo: {motivo}. {Diferencas(origem, nova)}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(nova, 0) with { Avisos = avisos };
    }

    internal static ProdutoResponse ToResponse(ProdutoSeguro p, int apolicesEmVigor) =>
        new(p.Id, p.RaizId, p.Versao, p.Activo, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.TaxaPremio, p.MargemPercentual,
            p.ImpostoPercentual, p.CapitalPorHectare, p.PrazoAdesaoDiasAposSementeira, p.MinimoCoberturaDadosPercentual,
            p.LimiteAutorizacaoAutomatica, p.MotivoAlteracao, p.CriadoPor ?? CriadoPorSeed, p.CreatedAt, apolicesEmVigor,
            p.Fases.OrderBy(f => f.DiaInicio)
                .Select(f =>
                {
                    var i = CatalogoIndicadores.Para(f.Indice);
                    return new FaseCoberturaResponse(f.Id, f.Nome, f.DiaInicio, f.DiaFim, f.PesoCapital, f.GatilhoMm, f.SaidaMm, f.Indice, i.Nome, i.Unidade);
                })
                .ToList(),
            p.RegiaoCodigo, CatalogoRegioes.Obter(p.RegiaoCodigo)?.Nome ?? "Todas as regiões", p.RaioMaximoEstacaoKm,
            p.Nome.Contains("[DEMO]"));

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
        Comparar("raio máximo até à estação (km)", antes.RaioMaximoEstacaoKm, depois.RaioMaximoEstacaoKm);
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
            if (fa[i].Indice != fd[i].Indice)
                mudancas.Add($"{n}: índice {fa[i].Indice} → {fd[i].Indice}");
            if (fa[i].DiaInicio != fd[i].DiaInicio || fa[i].DiaFim != fd[i].DiaFim)
                mudancas.Add($"{n}: dias {fa[i].DiaInicio}–{fa[i].DiaFim} → {fd[i].DiaInicio}–{fd[i].DiaFim}");
        }
        return mudancas.Count == 0 ? "Sem alteração de valores." : "Alterações: " + string.Join("; ", mudancas) + ".";
    }

    [GeneratedRegex(@"\s*·\s*v\d+$")]
    private static partial Regex SufixoVersao();
}
