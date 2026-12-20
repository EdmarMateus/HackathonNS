using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

public class FazendaService(
    IFazendaRepository repository,
    IAgricultorRepository agricultorRepository,
    IParcelaRepository parcelaRepository,
    OpcoesCobertura opcoes,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso,
    IActorContext actor) : IFazendaService
{
    public async Task<FazendaResponse> CreateAsync(CreateFazendaRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        if (nome.Length > 150)
            throw new DomainException("O nome deve ter no máximo 150 caracteres.");

        var area = AreaMapper.Ler(request.Area, request.AreaHectares, opcoes.AreaMaximaHa);
        var localizacao = LocalizacaoValidator.ValidateAndNormalize(request.Localizacao);

        // O Cliente cria sempre na sua carteira: o agricultorId do corpo é ignorado.
        var agricultorId = actor.Perfil == PerfilActor.Agricultor
            ? actor.AgricultorId ?? throw new AccaoNaoPermitidaException("A conta não está ligada a um agricultor.")
            : request.AgricultorId;
        var agricultor = await agricultorRepository.GetByIdAsync(agricultorId, ct)
            ?? throw new NotFoundException("Agricultor não encontrado.");

        if (await repository.ExistsByNomeAsync(agricultor.Id, nome, ct))
            throw new DomainException("Já existe uma fazenda com este nome para este agricultor.");

        var fazenda = new Fazenda
        {
            Nome = nome,
            Localizacao = localizacao,
            AreaHectares = area.Hectares,
            AreaUnidade = area.Unidade,
            AreaValorOriginal = area.Valor,
            AgricultorId = agricultor.Id
        };

        await repository.AddAsync(fazenda, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fazenda);
    }

    public async Task<FazendaResponse> UpdateAsync(Guid id, UpdateFazendaRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Fazenda, id, ct);
        var fazenda = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var nome = request.Nome?.Trim();
        if (nome is not null)
        {
            if (nome.Length is 0 or > 150)
                throw new DomainException("O nome é obrigatório (máximo 150 caracteres).");
            if (nome != fazenda.Nome && await repository.ExistsByNomeAsync(fazenda.AgricultorId, nome, ct))
                throw new DomainException("Já existe uma fazenda com este nome para este agricultor.");
            fazenda.Nome = nome;
        }
        if (request.Area is not null || request.AreaHectares is not null)
        {
            var area = AreaMapper.Ler(request.Area, request.AreaHectares, opcoes.AreaMaximaHa);
            var usada = await parcelaRepository.SumAreaByFazendaAsync(fazenda.Id, ct);
            if (area.Hectares < usada)
                throw new DomainException(
                    $"A área nova ({area.Hectares.ToArea()} ha) é menor que a soma das parcelas ({usada.ToArea()} ha).");
            fazenda.AreaHectares = area.Hectares;
            fazenda.AreaUnidade = area.Unidade;
            fazenda.AreaValorOriginal = area.Valor;
        }
        if (request.Localizacao is not null) fazenda.Localizacao = LocalizacaoValidator.ValidateAndNormalize(request.Localizacao);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fazenda);
    }

    public async Task<FazendaResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Fazenda, id, ct);
        var fazenda = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");
        return ToResponse(fazenda);
    }

    /// <summary>O Cliente vê só as suas (o filtro é sempre o agricultorId do token).</summary>
    public async Task<IReadOnlyList<FazendaResponse>> ListAsync(Guid? agricultorId, CancellationToken ct)
    {
        if (actor.Perfil == PerfilActor.Agricultor)
            agricultorId = actor.AgricultorId ?? Guid.Empty;
        return (await repository.ListAsync(agricultorId, ct)).Select(ToResponse).ToList();
    }

    private static FazendaResponse ToResponse(Fazenda f) =>
        new(f.Id, f.AgricultorId, f.Nome, f.AreaHectares, ToLocalizacaoResponse(f.Localizacao),
            f.AreaHectares, AreaMapper.Original(f.AreaHectares, f.AreaUnidade, f.AreaValorOriginal));

    internal static LocalizacaoResponse ToLocalizacaoResponse(Localizacao l) =>
        new(
            l.Provincia,
            l.Municipio,
            l.Comuna,
            l.Referencia,
            l.Latitude,
            l.Longitude,
            l.PrecisaoMetros,
            l.Origem,
            l.Provincia.GetDescription());
}
