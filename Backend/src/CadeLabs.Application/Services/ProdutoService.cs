using System.Text.RegularExpressions;
using CadeLabs.Application.Auditoria;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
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

    public async Task<ProdutoResponse> CriarVersaoAsync(Guid id, NovaVersaoProdutoRequest request, CancellationToken ct)
    {
        var produto = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Produto não encontrado.");
        var motivo = request.Motivo?.Trim() ?? string.Empty;
        var erros = new List<string>();
        if (request.LimiteAutorizacaoAutomatica < 0) erros.Add("O limite de autorização automática não pode ser negativo.");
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
            LimiteAutorizacaoAutomatica = request.LimiteAutorizacaoAutomatica,
            Risco = produto.Risco,
            Campanha = produto.Campanha,
            RegiaoCodigo = produto.RegiaoCodigo,
            Activo = true,
            Versao = novaVersao,
            ProdutoRaizId = produto.RaizId,
            MotivoAlteracao = motivo,
            CriadoPor = actor.Nome,
            CreatedAt = clock.AgoraUtc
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
                $"{nova.Nome} publicada (substitui a v{produto.Versao}). Motivo: {motivo}. Limite de autorização: {produto.LimiteAutorizacaoAutomatica:0.##} → {nova.LimiteAutorizacaoAutomatica:0.##} AOA.", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);

        return ToResponse(nova, 0) with { Avisos = avisos };
    }

    internal static ProdutoResponse ToResponse(ProdutoSeguro p, int apolicesEmVigor) =>
        new(p.Id, p.RaizId, p.Versao, p.Activo, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.Risco, p.LimiteAutorizacaoAutomatica, p.MotivoAlteracao,
            p.CriadoPor ?? CriadoPorSeed, p.CreatedAt, apolicesEmVigor, p.RegiaoCodigo, CatalogoRegioes.Obter(p.RegiaoCodigo)?.Nome ?? "Todas as regiões",
            p.Nome.Contains("[DEMO]"));

    private static string NomeBase(string nome) => SufixoVersao().Replace(nome, string.Empty).Trim();

    [GeneratedRegex(@"\s*·\s*v\d+$")]
    private static partial Regex SufixoVersao();
}
