using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

public interface ICoberturaService
{
    Task<CoberturaResumoResponse> ResumoAsync(CancellationToken ct);
    Task<MapaCoberturaResponse> MapaAsync(string? nivel, Guid? produtoId, CancellationToken ct);
    Task<ZonaCoberturaResponse> ZonaAsync(string codigo, CancellationToken ct);
    /// <summary>Pode vender-se no ponto da lavra? Não lança: devolve o código (ZONA_SEM_COBERTURA, ZONA_SO_GRELHA, ESTACAO_FORA_DO_RAIO).</summary>
    Task<VerificacaoCobertura> VerificarAsync(Localizacao localizacao, CancellationToken ct);
    /// <summary>
    /// Importação por ficheiro (F2): estado da província agora e com uma estação (nova ou com a série acrescentada), supondo-a
    /// validada. Estimativa para a prévia: a cobertura real é sempre calculada na hora.
    /// </summary>
    Task<(EstadoCobertura Actual, EstadoCobertura Estimado, IReadOnlyList<string> Motivos)> EstimarComEstacaoAsync(Provincia provincia,
        LocalObservacao estacao, SerieEstacao serie, CancellationToken ct);
}

/// <summary>
/// Cobertura de dados por província (P1g, só nível província). O estado calcula-se sempre das estações (LocalObservacao do tipo
/// Estação, pela província declarada) e das células da grelha; nunca se grava. Os mínimos são ParametroActuarial (Provisórios).
/// TODO(P1g): municípios, RecursoDados, lacunas e o painel de recursos.
/// </summary>
public class CoberturaService(
    IConsultasCobertura consultas,
    ILocalObservacaoRepository locais,
    IParametroActuarialRepository parametros,
    IProdutoSeguroRepository produtos,
    IGeoService geo,
    IClock clock) : ICoberturaService
{
    /// <summary>Atribuição obrigatória dos limites (copiada de Backend/dados/angola-provincias.geojson, campo "atribuicao").</summary>
    public const string AtribuicaoLimites =
        "Limites: geoBoundaries gbOpen AGO ADM1 (simplificado), CC BY 4.0, wmgeolab/geoBoundaries. Atribuição obrigatória.";
    public const string NivelInvalido = "COBERTURA_NIVEL_INVALIDO";
    public const string AvisoLimiteAnterior2024 = "ZONA_LIMITE_ANTERIOR_2024";
    public const string AvisoZonaLimitrofe = "ZONA_LIMITROFE";
    public const string ParametroInvalido = "PARAMETRO_INVALIDO";

    private sealed record Calculo(
        MinimosCobertura Minimos,
        IReadOnlyList<EstacaoAvaliada> Estacoes,
        IReadOnlyList<LocalObservacao> Locais,
        IReadOnlySet<RegiaoClimatica> Calibradas)
    {
        public IEnumerable<EstacaoAvaliada> QueContam => Estacoes.Where(e => e.Conta);
    }

    public async Task<CoberturaResumoResponse> ResumoAsync(CancellationToken ct)
    {
        var c = await CalcularAsync(ct);
        var linhas = (await ZonasAsync(ct)).Select(z =>
        {
            var a = Avaliar(c, z);
            return new ProvinciaCoberturaResponse(z.Codigo, z.Nome, a.Estado, a.Estado.GetDescription(), CoberturaCalculator.CorToken(a.Estado),
                a.Estado >= c.Minimos.MinimoEfectivo, a.Alertas);
        }).ToList();
        var porEstado = Enum.GetValues<EstadoCobertura>().ToDictionary(e => e.ToString(), e => linhas.Count(l => l.Estado == e));
        return new CoberturaResumoResponse(c.Minimos.MinimoVenda, porEstado, linhas, clock.AgoraUtc);
    }

    public async Task<MapaCoberturaResponse> MapaAsync(string? nivel, Guid? produtoId, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(nivel) && !nivel.Trim().Equals("provincia", StringComparison.OrdinalIgnoreCase))
            throw new ValidacaoException(NivelInvalido, "nivel", "Só há o nível provincia (municípios ficam para mais tarde).");
        ProdutoSeguro? produto = null;
        if (produtoId is { } pid)
            produto = await produtos.GetByIdAsync(pid, ct) ?? throw new NotFoundException("Produto não encontrado.");

        var c = await CalcularAsync(ct);
        var features = new List<FeatureCoberturaResponse>();
        foreach (var z in await ZonasAsync(ct))
        {
            var a = Avaliar(c, z);
            var validadas = a.Estacoes.Where(e => e.Local.Estado == EstadoLocalObservacao.Validado && e.Serie is not null).ToList();
            var proxima = FonteChuvaService.MaisProxima(z.CentroideLatitude, z.CentroideLongitude, c.QueContam, e => (e.Local.Latitude, e.Local.Longitude));
            var propriedades = new Dictionary<string, object?>
            {
                ["codigo"] = z.Codigo,
                ["nome"] = z.Nome,
                ["estado"] = a.Estado.ToString(),
                ["corToken"] = CoberturaCalculator.CorToken(a.Estado),
                ["numeroEstacoes"] = a.Estacoes.Count(e => e.Local.Estado == EstadoLocalObservacao.Validado),
                ["nEstacoes"] = a.Estacoes.Count(e => e.Local.Estado == EstadoLocalObservacao.Validado), // nome pedido pelo front (fecho T6)
                ["anosDeSerie"] = validadas.Count == 0 ? null : validadas.Max(e => e.AnosDeSerie),
                ["distanciaEstacaoMaisProximaKm"] = proxima.Estacao is null ? null : Math.Round(proxima.Km, 1),
                ["vendavel"] = Vendavel(z, a, c.Minimos, produto),
                ["limiteAnterior2024"] = z.LimiteAnterior2024,
                ["ultimaActualizacao"] = a.Estacoes.Where(e => e.Serie is not null).Select(e => (DateOnly?)e.Serie!.Ultima).Max()?.ToString("yyyy-MM-dd")
            };
            features.Add(new FeatureCoberturaResponse("Feature", Geometria(z), propriedades));
        }
        return new MapaCoberturaResponse("FeatureCollection", AtribuicaoLimites, features);
    }

    public async Task<ZonaCoberturaResponse> ZonaAsync(string codigo, CancellationToken ct)
    {
        var zonas = await ZonasAsync(ct);
        var provincia = CatalogoProvincias.Ler(codigo);
        var z = zonas.FirstOrDefault(x => x.Codigo.Equals(codigo?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? zonas.FirstOrDefault(x => provincia is not null && x.Provincia == provincia)
                ?? throw new NotFoundException("Zona não encontrada.");
        var c = await CalcularAsync(ct);
        var a = Avaliar(c, z);

        // A estação liga-se à província declarada; com polígono, confirma-se que o ponto cai dentro (só aviso se não cair).
        var avisos = new List<string>();
        Models.FeatureGeo? poligono = null;
        if (z.GeometriaGeoJson is { } g)
        {
            var leitura = geo.LerGeoJson(g);
            poligono = leitura.Features.Count > 0 ? leitura.Features[0] : null;
            if (z.LimiteAnterior2024)
                avisos.Add($"O polígono de {z.Nome} é anterior à Lei 14/24 (inclui território de uma província nova): \"dentro\" é aproximado.");
        }
        else
            avisos.Add($"{z.Nome} não tem polígono próprio (o ficheiro de limites é anterior à Lei 14/24): o mapa mostra só o centroide " +
                       "e a província das estações não se confirma pelo ponto.");

        var estacoes = a.Estacoes.Select(e =>
        {
            bool? dentro = poligono is null ? null : geo.Contem(poligono, e.Local.Latitude, e.Local.Longitude);
            if (dentro == false)
                avisos.Add($"A estação {e.Local.Codigo} está declarada em {z.Nome}, mas o ponto cai fora do polígono" +
                           $"{(z.LimiteAnterior2024 ? " (limite anterior a 2024)" : "")}. Confirme as coordenadas ou a província.");
            return new EstacaoZonaResponse(e.Local.Id, e.Local.Codigo, e.Local.Latitude, e.Local.Longitude, e.Local.Estado,
                e.Serie?.Primeira, e.Serie?.Ultima, e.AnosDeSerie, e.CompletudePct, e.SuspeitosPct, e.Conta, e.Motivos, dentro);
        }).ToList();

        var m = c.Minimos;
        return new ZonaCoberturaResponse(z.Codigo, z.Nome, z.Nivel, a.Estado, a.Estado.GetDescription(), CoberturaCalculator.CorToken(a.Estado),
            a.Estado >= m.MinimoEfectivo, a.Porque, a.OQueFalta, a.Alertas, avisos, estacoes, a.Celulas,
            z.CentroideLatitude, z.CentroideLongitude, z.CentroideOrigem, z.GeometriaGeoJson is not null, z.LimiteAnterior2024,
            z.FonteLimites, z.Licenca,
            new MinimosCoberturaResponse(m.AnosSerieMin, m.CompletudeMinPct, m.RaioKm, m.SuspeitosMaxPct, m.MinimoVenda, m.AceitaSoGrelha),
            RecursosEmFalta(a.Estado));
    }

    public async Task<VerificacaoCobertura> VerificarAsync(Localizacao localizacao, CancellationToken ct)
    {
        var c = await CalcularAsync(ct);
        var nome = CatalogoProvincias.Obter(localizacao.Provincia).Nome;
        var a = AvaliarProvincia(c, localizacao.Provincia, nome);
        var (lat, lon, _) = FonteChuvaService.PontoDaLavra(localizacao);
        var proxima = FonteChuvaService.MaisProxima(lat, lon, c.QueContam, e => (e.Local.Latitude, e.Local.Longitude));
        var v = CoberturaCalculator.Verificar(nome, a, c.Minimos,
            proxima.Estacao is null ? null : (proxima.Estacao.Local.Codigo, Math.Round(proxima.Km, 1)));
        var zona = (await ZonasAsync(ct)).FirstOrDefault(z => z.Provincia == localizacao.Provincia);
        var avisos = new List<string>();
        if (zona is { LimiteAnterior2024: true })
            avisos.Add($"{AvisoLimiteAnterior2024}: o limite de {nome} é anterior à Lei 14/24; a lavra pode ficar numa província nova (só aviso).");
        else if (zona is { GeometriaGeoJson: null })
            avisos.Add($"{AvisoZonaLimitrofe}: {nome} ainda não tem polígono próprio (zona limítrofe da divisão de 2024); a província da lavra não se confirma pelo ponto (só aviso).");
        return v with { Avisos = avisos };
    }

    /// <summary>O que falta para subir de estado e o endpoint que o resolve (fecho T6).</summary>
    public static IReadOnlyList<RecursoEmFaltaResponse> RecursosEmFalta(EstadoCobertura estado)
    {
        var grelha = new RecursoEmFaltaResponse("celulas_grelha", "Células da grelha de satélite (contrato observacao_v1) na província.",
            "POST", "/api/v1/observacoes/importar", EstadoCobertura.SoGrelha);
        // Importação por ficheiro (F1): a série entra pelo formulário, um ficheiro de cada vez (a entrada em massa saiu do contrato).
        var serie = new RecursoEmFaltaResponse("serie_estacao", "Série diária de uma estação da NOSSA (um ficheiro por estação, com a província e o município).",
            "POST", "/api/v1/ficheiros-dados", EstadoCobertura.EstacaoParcial);
        var validar = new RecursoEmFaltaResponse("validar_estacao", "Validar a estação importada (coordenadas e qualidade), com motivo.",
            "PUT", "/api/v1/estacoes/{id}/estado", EstadoCobertura.EstacaoParcial);
        // TODO(P11b): ainda não há endpoint de calibração; a margem de erro já se regista.
        var calibrar = new RecursoEmFaltaResponse("calibracao_homologada",
            "Margem de erro e calibração de uma fonte homologadas na região (a calibração ainda não tem endpoint, TODO(P11b)).",
            "POST", "/api/v1/fontes/{id}/margens", EstadoCobertura.Calibrada);
        return estado switch
        {
            EstadoCobertura.SemDados => [grelha, serie, validar],
            EstadoCobertura.SoGrelha => [serie, validar],
            EstadoCobertura.EstacaoParcial => [calibrar],
            _ => []
        };
    }

    private async Task<IReadOnlyList<ZonaGeografica>> ZonasAsync(CancellationToken ct) =>
        (await consultas.ZonasAsync(ct))
            .Where(z => z.Nivel == NivelZona.Provincia && z.Provincia is { } p && CatalogoProvincias.Suportada(p))
            .OrderBy(z => z.Nome, StringComparer.InvariantCulture).ToList();

    private async Task<Calculo> CalcularAsync(CancellationToken ct)
    {
        var m = await MinimosAsync(ct);
        var todos = (await locais.ListAsync(ct)).Where(l => l.Estado != EstadoLocalObservacao.Fundida).ToList();
        var series = (await consultas.SeriesEstacoesAsync(ct)).ToDictionary(s => s.LocalId);
        var estacoes = todos.Where(l => l.Tipo == TipoLocalObservacao.Estacao)
            .Select(l => CoberturaCalculator.AvaliarEstacao(l, series.GetValueOrDefault(l.Id), m)).ToList();
        return new Calculo(m, estacoes, todos, await consultas.RegioesCalibradasAsync(ct));
    }

    public async Task<(EstadoCobertura Actual, EstadoCobertura Estimado, IReadOnlyList<string> Motivos)> EstimarComEstacaoAsync(Provincia provincia,
        LocalObservacao estacao, SerieEstacao serie, CancellationToken ct)
    {
        var c = await CalcularAsync(ct);
        var actual = AvaliarProvincia(c, provincia, provincia.GetDescription());
        var nova = CoberturaCalculator.AvaliarEstacao(estacao, serie, c.Minimos);
        var outras = c.Estacoes.Where(e => !e.Local.Codigo.Equals(estacao.Codigo, StringComparison.OrdinalIgnoreCase));
        var estimada = AvaliarProvincia(c with { Estacoes = [.. outras, nova] }, provincia, provincia.GetDescription());
        return (actual.Estado, estimada.Estado, nova.Motivos);
    }

    private static AvaliacaoZona Avaliar(Calculo c, ZonaGeografica z) =>
        z.Provincia is { } p
            ? AvaliarProvincia(c, p, z.Nome)
            : CoberturaCalculator.AvaliarZona(z.Nome, [], 0, false, c.Minimos);

    private static AvaliacaoZona AvaliarProvincia(Calculo c, Provincia p, string nome)
    {
        var estacoes = c.Estacoes.Where(e => e.Local.Provincia == p).OrderBy(e => e.Local.Codigo).ToList();
        var celulas = c.Locais.Count(l => l.Tipo == TipoLocalObservacao.Celula && l.Provincia == p);
        return CoberturaCalculator.AvaliarZona(nome, estacoes, celulas, c.Calibradas.Contains(CatalogoProvincias.RegiaoClimatica(p)), c.Minimos);
    }

    /// <summary>Estado no mínimo; com produto, também activo e da região da província (se o produto for regional).</summary>
    private static bool Vendavel(ZonaGeografica z, AvaliacaoZona a, MinimosCobertura m, ProdutoSeguro? produto) =>
        a.Estado >= m.MinimoEfectivo
        && (produto is null || produto.Activo && (produto.RegiaoCodigo.Length == 0
            || z.Provincia is { } p && CatalogoProvincias.Obter(p).RegiaoCodigo == produto.RegiaoCodigo));

    private static JsonElement Geometria(ZonaGeografica z)
    {
        if (z.GeometriaGeoJson is { } g)
        {
            using var doc = JsonDocument.Parse(g);
            return doc.RootElement.Clone();
        }
        return JsonSerializer.SerializeToElement(new { type = "Point", coordinates = new[] { z.CentroideLongitude, z.CentroideLatitude } });
    }

    private async Task<MinimosCobertura> MinimosAsync(CancellationToken ct)
    {
        var p = await LeitorParametros.ObterAsync(parametros, CodigosParametros.Cobertura, clock.Hoje, ct);
        var nivel = p[CodigosParametros.CoberturaMinimaProduto].Valor;
        if (nivel != decimal.Truncate(nivel) || !Enum.IsDefined(typeof(EstadoCobertura), (int)nivel))
            throw new ValidacaoException(ParametroInvalido, CodigosParametros.CoberturaMinimaProduto,
                $"{CodigosParametros.CoberturaMinimaProduto} tem de ser 1, 2, 3 ou 4 (está {nivel}).");
        return new MinimosCobertura(p[CodigosParametros.CoberturaSerieAnosMin].Valor, p[CodigosParametros.CoberturaCompletudeMinPct].Valor,
            p[CodigosParametros.CoberturaRaioEstacaoKm].Valor, p[CodigosParametros.CoberturaSuspeitosMaxPct].Valor, (EstadoCobertura)(int)nivel,
            p[CodigosParametros.CoberturaAceitaSoGrelha].Valor == 1m);
    }
}
