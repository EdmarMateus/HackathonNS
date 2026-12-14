using System.Security.Cryptography;
using System.Text;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class CamadaGeograficaService(
    ICamadaGeograficaRepository camadas,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IGeoService geo,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesOnboarding opcoes,
    IUnitOfWork unitOfWork) : ICamadaGeograficaService
{
    public const string Metodo =
        "Ponto dentro de Polygon/MultiPolygon por ray casting em graus WGS84 tratados como plano, com caixa envolvente como pré-filtro. " +
        "A fronteira conta como dentro; dentro de um buraco é fora. Serve para 'está dentro?', não para áreas.";

    public async Task<CamadaGeograficaResponse> ReceberAsync(string nome, string origem, byte[] conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "receber uma camada geográfica");
        if (conteudo.Length == 0) throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "O ficheiro está vazio.");
        if (conteudo.Length > opcoes.MaxBytesPorLote)
            throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro tem mais de {opcoes.MaxBytesPorLote} bytes.");
        var hash = Convert.ToHexString(SHA256.HashData(conteudo)).ToLowerInvariant();
        if (await camadas.GetByHashAsync(hash, ct) is { } existente)
            return ToResponse(existente, geo.LerGeoJson(existente.GeoJson).Avisos, nova: false);

        string texto;
        try { texto = new UTF8Encoding(false, true).GetString(conteudo); }
        catch (DecoderFallbackException) { throw new ValidacaoException("CODIFICACAO_INVALIDA", "ficheiro", "O GeoJSON tem de estar em UTF-8."); }
        var leitura = geo.LerGeoJson(texto);
        if (leitura.Erros.Count > 0)
            throw new ValidacaoException("GEOJSON_INVALIDO", "O GeoJSON tem erros: nada foi guardado.", leitura.Erros);

        var camada = new CamadaGeografica
        {
            Nome = string.IsNullOrWhiteSpace(nome) ? "camada" : nome.Trim()[..Math.Min(nome.Trim().Length, 200)],
            Origem = string.IsNullOrWhiteSpace(origem) ? "por indicar" : origem.Trim()[..Math.Min(origem.Trim().Length, 100)],
            HashSha256 = hash,
            GeoJson = texto,
            NumeroPoligonos = leitura.Features.Sum(f => f.Poligonos.Count),
            RecebidoEm = clock.AgoraUtc,
            RecebidoPor = actor.Nome
        };
        await camadas.AddAsync(camada, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberCamadaGeografica, EntidadesAuditoria.CamadaGeografica, camada.Id,
            $"Antes: não existia. Depois: camada \"{camada.Nome}\" de {camada.Origem}, {leitura.Features.Count} features, {camada.NumeroPoligonos} polígonos, " +
            $"sha256 {hash}.{(leitura.Avisos.Count > 0 ? $" Avisos: {string.Join(" ", leitura.Avisos)}" : "")}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(camada, leitura.Avisos, nova: true);
    }

    public async Task<IReadOnlyList<CamadaGeograficaResponse>> ListAsync(CancellationToken ct) =>
        (await camadas.ListAsync(ct)).Select(c => ToResponse(c, [], nova: false)).ToList();

    public async Task<PontoNaCamadaResponse> ContemAsync(Guid camadaId, double latitude, double longitude, CancellationToken ct)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new ValidacaoException("COORDENADAS_INVALIDAS", "latitude", "Latitude entre −90 e 90, longitude entre −180 e 180.");
        var camada = await camadas.GetByIdAsync(camadaId, ct) ?? throw new NotFoundException("Camada geográfica não encontrada.");
        var feature = geo.Encontrar(geo.LerGeoJson(camada.GeoJson).Features, latitude, longitude);
        var explicacao = feature is null
            ? $"O ponto ({latitude}, {longitude}) não cai em nenhum polígono de \"{camada.Nome}\"."
            : $"O ponto ({latitude}, {longitude}) cai no polígono {feature.Indice} de \"{camada.Nome}\".";
        return new PontoNaCamadaResponse(camada.Id, latitude, longitude, feature is not null, feature?.Indice, feature?.Propriedades, Metodo, explicacao);
    }

    public async Task<PontoNaCamadaResponse> ValidarParcelaAsync(Guid parcelaId, Guid camadaId, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(parcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        if (fazenda.Localizacao.Latitude is not { } lat || fazenda.Localizacao.Longitude is not { } lon)
            throw new ValidacaoException("SEM_COORDENADAS", "parcelaId",
                $"A fazenda {fazenda.Nome} não tem coordenadas: não é possível validar o ponto da parcela.");
        var r = await ContemAsync(camadaId, lat, lon, ct);
        return r with
        {
            Explicacao = $"Parcela {parcela.Nome} (ponto da fazenda {fazenda.Nome}): " + r.Explicacao +
                         " A parcela ainda não tem coordenadas próprias; usa-se o ponto da fazenda."
        };
    }

    private static CamadaGeograficaResponse ToResponse(CamadaGeografica c, IReadOnlyList<string> avisos, bool nova) =>
        new(c.Id, c.Nome, c.Origem, c.HashSha256, c.NumeroPoligonos, c.RecebidoEm, c.RecebidoPor, avisos, nova);
}
