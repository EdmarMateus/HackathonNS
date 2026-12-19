using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public class ParcelaService(
    IParcelaRepository repository,
    IParcelaCulturaRepository culturaRepository,
    IFazendaRepository fazendaRepository,
    OpcoesCobertura opcoes,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso,
    IActorContext actor,
    ICamadasPiloto camadas,
    IReferenciaService referencias,
    IParametroActuarialRepository parametros) : IParcelaService
{
    public const string ForaDoPiloto = "FORA_DO_PILOTO";
    public const string MunicipioInvalido = "MUNICIPIO_INVALIDO";

    public async Task<ParcelaResponse> CreateAsync(CreateParcelaRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        var campanha = LerCampanha(request.Campanha);
        var culturas = request.Culturas is { Count: > 0 }
            ? request.Culturas
            : request.Cultura is { } c ? [new CulturaParcelaRequest(c, 100m)] : throw new DomainException("Indique a cultura da parcela.");
        ValidarCulturas(culturas);

        var area = AreaMapper.Ler(request.Area, request.AreaHectares, opcoes.AreaMaximaHa);
        await acesso.ExigirAsync(RecursoProtegido.Fazenda, request.FazendaId, ct);
        var fazenda = await fazendaRepository.GetByIdAsync(request.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");

        if (await repository.ExistsByNomeAsync(fazenda.Id, nome, ct))
            throw new DomainException("Já existe uma parcela com este nome nesta fazenda.");

        var somaAreas = await repository.SumAreaByFazendaAsync(fazenda.Id, ct) + area.Hectares;
        if (somaAreas > fazenda.AreaHectares)
            throw new DomainException(
                $"A soma das áreas das parcelas ({somaAreas.ToArea()} ha) excede a área da fazenda ({fazenda.AreaHectares.ToArea()} ha).");

        var parcela = new Parcela
        {
            Nome = nome,
            // Campo antigo: a cultura com maior percentagem.
            Cultura = culturas.OrderByDescending(x => x.PercentagemArea).First().Cultura,
            AreaHectares = area.Hectares,
            AreaUnidade = area.Unidade,
            AreaValorOriginal = area.Valor,
            FazendaId = fazenda.Id
        };
        await MarcarAsync(parcela, fazenda, request.Geometria, request.Municipio, request.FonteAgua, ct);
        await repository.AddAsync(parcela, ct);
        var itens = new List<ParcelaCultura>();
        foreach (var x in culturas)
        {
            var item = new ParcelaCultura { ParcelaId = parcela.Id, Cultura = x.Cultura, Campanha = campanha, PercentagemArea = x.PercentagemArea };
            await culturaRepository.AddAsync(item, ct);
            itens.Add(item);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(parcela, campanha, itens, new HashSet<Guid>());
    }

    public async Task<ParcelaResponse> UpdateAsync(Guid id, UpdateParcelaRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, id, ct);
        var parcela = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var nome = request.Nome?.Trim();
        if (nome is not null)
        {
            if (nome.Length is 0 or > 150)
                throw new DomainException("O nome é obrigatório (máximo 150 caracteres).");
            if (nome != parcela.Nome && await repository.ExistsByNomeAsync(parcela.FazendaId, nome, ct))
                throw new DomainException("Já existe uma parcela com este nome nesta fazenda.");
            parcela.Nome = nome;
        }
        if (request.Area is not null || request.AreaHectares is not null)
        {
            var area = AreaMapper.Ler(request.Area, request.AreaHectares, opcoes.AreaMaximaHa);
            var fazenda = await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
            var soma = await repository.SumAreaByFazendaAsync(fazenda.Id, ct) - parcela.AreaHectares + area.Hectares;
            if (soma > fazenda.AreaHectares)
                throw new DomainException(
                    $"A soma das áreas das parcelas ({soma.ToArea()} ha) excede a área da fazenda ({fazenda.AreaHectares.ToArea()} ha).");
            parcela.AreaHectares = area.Hectares;
            parcela.AreaUnidade = area.Unidade;
            parcela.AreaValorOriginal = area.Valor;
        }
        await MarcarAsync(parcela, null, request.Geometria, request.Municipio, request.FonteAgua, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(parcela.Id, ct);
    }

    public async Task<ParcelaResponse> DefinirGeometriaAsync(Guid id, DefinirGeometriaRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, id, ct);
        var parcela = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        await MarcarAsync(parcela, null, request.Geometria, null, null, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(parcela.Id, ct);
    }

    /// <summary>
    /// O que se marca no mapa: desenho, área medida, província (pelos limites do piloto), município, referência (A.1) e fonte de água.
    /// Um ponto fora das três províncias é recusado.
    /// </summary>
    private async Task MarcarAsync(Parcela parcela, Fazenda? fazenda, System.Text.Json.JsonElement? geometria, string? municipio, FonteAguaRequest? agua, CancellationToken ct)
    {
        if (geometria is { ValueKind: not (System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined) } desenho)
        {
            var g = Calculators.GeometriaParcela.Ler(desenho);
            var provincia = camadas.ProvinciaEm(g.Latitude, g.Longitude);
            if (provincia is null || !CatalogoProvincias.Suportada(provincia.Value) || g.Vertices.Any(v => camadas.ProvinciaEm(v.Lat, v.Lon) is null))
                throw new ValidacaoException(ForaDoPiloto, "geometria", "Fora da zona coberta pelo piloto");
            (parcela.GeometriaGeoJson, parcela.Latitude, parcela.Longitude, parcela.AreaMedidaHa) = (g.GeoJson, g.Latitude, g.Longitude, g.AreaHa);
            if (parcela.Provincia != provincia) parcela.Municipio = null;
            parcela.Provincia = provincia;
            var r = await referencias.EscolherAsync(g.Latitude, g.Longitude, provincia.Value, await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct), ct);
            (parcela.ReferenciaCodigo, parcela.ReferenciaNome, parcela.ReferenciaEstacao, parcela.ReferenciaVirtual, parcela.ReferenciaDistanciaKm, parcela.ReferenciaMotivo) =
                (r.Codigo, r.Nome, r.EhEstacao, r.Virtual, r.DistanciaKm, r.Motivo);
        }
        if (parcela.Provincia is { } p)
        {
            if (!string.IsNullOrWhiteSpace(municipio))
                parcela.Municipio = CatalogoMunicipios.NormalizarOuNull(p, municipio)
                    ?? throw new ValidacaoException(MunicipioInvalido, "municipio", $"Município de {p.GetDescription()}: {string.Join(", ", CatalogoMunicipios.De(p))}.");
            else if (parcela.Municipio is null)
            {
                fazenda ??= await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct);
                if (fazenda?.Localizacao?.Provincia == p) parcela.Municipio = fazenda.Localizacao.Municipio;
            }
        }
        if (agua is not null)
        {
            if (!Enum.IsDefined(agua.Tipo)) throw new DomainException("A fonte de água é inválida.");
            (parcela.FonteAgua, parcela.FonteAguaTodoOAno) = (agua.Tipo, agua.Tipo == TipoFonteAgua.SoChuva ? null : agua.TodoOAno);
        }
    }

    public async Task<ParcelaResponse> DefinirCulturasAsync(Guid id, DefinirCulturasRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, id, ct);
        var parcela = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var campanha = LerCampanha(request.Campanha);
        var novas = request.Culturas ?? [];
        if (novas.Count == 0)
            throw new DomainException("Indique pelo menos uma cultura.");
        ValidarCulturas(novas);

        var actuais = (await culturaRepository.ListByParcelasAsync([parcela.Id], campanha, ct)).ToList();
        var comApolice = await culturaRepository.ComApoliceAsync(actuais.Select(a => a.Id).ToList(), ct);

        foreach (var a in actuais.Where(a => novas.All(n => n.Cultura != a.Cultura)))
        {
            if (comApolice.Contains(a.Id))
                throw new DomainException($"{a.Cultura.GetDescription()} já tem apólice nesta campanha e não pode ser retirada da parcela.");
            culturaRepository.Remove(a);
            actuais.Remove(a);
        }
        foreach (var n in novas)
        {
            var existente = actuais.FirstOrDefault(a => a.Cultura == n.Cultura);
            if (existente is null)
            {
                existente = new ParcelaCultura { ParcelaId = parcela.Id, Cultura = n.Cultura, Campanha = campanha };
                await culturaRepository.AddAsync(existente, ct);
                actuais.Add(existente);
            }
            else if (existente.PercentagemArea != n.PercentagemArea && comApolice.Contains(existente.Id))
                throw new DomainException(
                    $"{n.Cultura.GetDescription()} já tem apólice com {existente.PercentagemArea:0.##}% da área; a percentagem não pode mudar nesta campanha.");
            existente.PercentagemArea = n.PercentagemArea;
        }
        parcela.Cultura = actuais.OrderByDescending(x => x.PercentagemArea).First().Cultura;
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(parcela, campanha, actuais, comApolice);
    }

    public async Task<IReadOnlyList<ParcelaCulturaResponse>> ListCulturasAsync(Guid id, string? campanha, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, id, ct);
        var parcela = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var itens = await culturaRepository.ListByParcelasAsync([parcela.Id], campanha is null ? null : LerCampanha(campanha), ct);
        var comApolice = await culturaRepository.ComApoliceAsync(itens.Select(i => i.Id).ToList(), ct);
        return itens.Select(i => ToCultura(parcela, i, comApolice)).ToList();
    }

    public async Task<ParcelaResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, id, ct);
        var parcela = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        return (await ComCulturasAsync([parcela], ct))[0];
    }

    /// <summary>O Cliente vê só as parcelas das suas fazendas (fazenda alheia → 404).</summary>
    public async Task<IReadOnlyList<ParcelaResponse>> ListAsync(Guid? fazendaId, CancellationToken ct)
    {
        if (actor.Perfil == PerfilActor.Agricultor)
        {
            if (fazendaId is { } f)
                await acesso.ExigirAsync(RecursoProtegido.Fazenda, f, ct);
            else
                return await ComCulturasAsync(actor.AgricultorId is { } a ? await repository.ListByAgricultorAsync(a, ct) : [], ct);
        }
        return await ComCulturasAsync(await repository.ListAsync(fazendaId, ct), ct);
    }

    private async Task<IReadOnlyList<ParcelaResponse>> ComCulturasAsync(IReadOnlyList<Parcela> parcelas, CancellationToken ct)
    {
        var campanha = Campanha.De(clock.Hoje);
        var itens = await culturaRepository.ListByParcelasAsync(parcelas.Select(p => p.Id).ToList(), campanha, ct);
        var comApolice = await culturaRepository.ComApoliceAsync(itens.Select(i => i.Id).ToList(), ct);
        return parcelas.Select(p => ToResponse(p, campanha, itens.Where(i => i.ParcelaId == p.Id).ToList(), comApolice)).ToList();
    }

    private string LerCampanha(string? campanha)
    {
        if (string.IsNullOrWhiteSpace(campanha))
            return Campanha.De(clock.Hoje);
        var c = campanha.Trim();
        if (!Campanha.Valida(c))
            throw new DomainException("A campanha deve ter o formato \"2026/2027\".");
        return c;
    }

    private void ValidarCulturas(IReadOnlyList<CulturaParcelaRequest> culturas)
    {
        foreach (var c in culturas)
        {
            if (!Enum.IsDefined(c.Cultura) || !opcoes.CulturasActivas.Contains(c.Cultura))
                throw new DomainException($"A cultura é inválida ou não está activa (use {string.Join(", ", opcoes.CulturasActivas.Select(x => x.GetDescription()))}).");
            if (c.PercentagemArea is <= 0 or > 100)
                throw new DomainException($"{c.Cultura.GetDescription()}: a percentagem da área tem de estar entre 0 e 100.");
        }
        var repetida = culturas.GroupBy(c => c.Cultura).FirstOrDefault(g => g.Count() > 1);
        if (repetida is not null)
            throw new DomainException($"{repetida.Key.GetDescription()} aparece mais de uma vez. Cada cultura só pode estar uma vez por campanha.");
        if (culturas.Count > opcoes.MaxCulturasPorParcela)
            throw new DomainException(
                $"Esta parcela já tem {opcoes.MaxCulturasPorParcela} culturas nesta campanha (o máximo é {opcoes.MaxCulturasPorParcela}).");
        var soma = culturas.Sum(c => c.PercentagemArea);
        if (soma > 100m)
            throw new DomainException($"A soma das percentagens é {soma:0.##}%: não pode passar 100% da parcela.");
    }

    internal static ParcelaResponse ToResponse(Parcela p, string campanha, IReadOnlyList<ParcelaCultura> itens, IReadOnlySet<Guid> comApolice)
    {
        var culturas = itens.OrderByDescending(i => i.PercentagemArea).Select(i => ToCultura(p, i, comApolice)).ToList();
        // Parcelas antigas sem culturas registadas nesta campanha: a cultura antiga a 100% (sem id).
        if (culturas.Count == 0)
            culturas.Add(new ParcelaCulturaResponse(Guid.Empty, p.Cultura, p.Cultura.GetDescription(), campanha, 100m,
                p.AreaHectares, AreaMapper.Original(p.AreaHectares, p.AreaUnidade, p.AreaValorOriginal), false));
        return new(p.Id, p.FazendaId, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.AreaHectares, p.AreaHectares,
            AreaMapper.Original(p.AreaHectares, p.AreaUnidade, p.AreaValorOriginal), campanha, culturas,
            Math.Max(0m, 100m - culturas.Sum(c => c.PercentagemArea)), p.GeometriaGeoJson, p.Latitude, p.Longitude, p.AreaMedidaHa)
        {
            Provincia = p.Provincia, ProvinciaNome = p.Provincia?.GetDescription(), Municipio = p.Municipio,
            Referencia = p.ReferenciaCodigo is { } codigo
                ? new(codigo, p.ReferenciaNome ?? codigo, p.ReferenciaEstacao ?? false, p.ReferenciaVirtual ?? false, p.ReferenciaDistanciaKm ?? 0, p.ReferenciaMotivo ?? "") : null,
            FonteAgua = p.FonteAgua is { } agua ? new(agua, agua.GetDescription(), p.FonteAguaTodoOAno) : null
        };
    }

    private static ParcelaCulturaResponse ToCultura(Parcela p, ParcelaCultura i, IReadOnlySet<Guid> comApolice)
    {
        var area = AreaMapper.Fraccao(p.AreaHectares, p.AreaUnidade, i.PercentagemArea);
        return new ParcelaCulturaResponse(i.Id, i.Cultura, i.Cultura.GetDescription(), i.Campanha, i.PercentagemArea,
            area.Hectares, area, comApolice.Contains(i.Id));
    }
}
