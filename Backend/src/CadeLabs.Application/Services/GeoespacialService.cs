using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

public interface IGeoespacialService
{
    Task<RecepcaoGgpenResponse> RegistarIndicesAsync(IndicesVegetacaoRequest request, CancellationToken ct);
    Task<IReadOnlyList<IndiceVegetacaoResponse>> IndicesAsync(Guid? parcelaId, Provincia? provincia, DateOnly? de, DateOnly? ate, CancellationToken ct);
    Task<RecepcaoGgpenResponse> RegistarAreasAsync(AreasAgricolasRequest request, CancellationToken ct);
    Task<IReadOnlyList<AreaAgricolaResponse>> AreasAsync(Provincia? provincia, CancellationToken ct);
    /// <summary>PARCELA_FORA_DE_AREA_AGRICOLA quando a província tem áreas delimitadas e o ponto da lavra não cai em nenhuma. Nunca bloqueia.</summary>
    Task<string?> AvisoAreaAgricolaAsync(Localizacao localizacao, CancellationToken ct);
    Task<IReadOnlyList<TemperaturaResponse>> TemperaturasAsync(Guid estacaoId, DateOnly? de, DateOnly? ate, CancellationToken ct);
}

/// <summary>
/// Dados geoespaciais do GGPEN (fecho dos dados, D8): NDVI e áreas agrícolas. O NDVI é evidência de impacto (explicação e painel):
/// não activa nem bloqueia pagamentos (NDVI_PODE_SUSPENDER_PAGAMENTO, por omissão 0). Idempotente por idExterno.
/// </summary>
public class GeoespacialService(
    IDadosQualidadeRepository repo,
    IParcelaRepository parcelas,
    IAuditoriaService auditoria,
    IClock clock,
    IUnitOfWork unitOfWork) : IGeoespacialService
{
    public const string ForaDeAreaAgricola = "PARCELA_FORA_DE_AREA_AGRICOLA";
    public const int MaxItens = 1000;
    public const string NotaNdvi = "Evidência de impacto (GGPEN). Não activa nem bloqueia pagamentos.";

    public async Task<RecepcaoGgpenResponse> RegistarIndicesAsync(IndicesVegetacaoRequest request, CancellationToken ct)
    {
        var itens = Validar(request?.Itens);
        int novos = 0, existentes = 0;
        var erros = new List<string>();
        var vistos = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < itens.Count; i++)
        {
            var x = itens[i];
            string? Erro(string codigo, string m) { erros.Add($"itens[{i}]: {codigo}: {m}"); return null; }
            var id = x.IdExterno?.Trim() ?? "";
            if (id.Length is 0 or > 100) { Erro("ID_EXTERNO_INVALIDO", "idExterno obrigatório (até 100 caracteres)."); continue; }
            if (!string.Equals(x.Indice?.Trim(), "NDVI", StringComparison.OrdinalIgnoreCase)) { Erro("INDICE_DESCONHECIDO", "Só NDVI é aceite."); continue; }
            if (x.Valor is < -1 or > 1) { Erro("VALOR_FORA_DO_INTERVALO", "O NDVI fica entre -1 e 1."); continue; }
            if (x.ResolucaoMetros is <= 0 or > 100_000) { Erro("RESOLUCAO_INVALIDA", "Resolução em metros (1 a 100 000)."); continue; }
            if (x.Data > clock.Hoje) { Erro("DATA_FUTURA", "A data não pode ser futura."); continue; }
            if (x.Provincia is null && x.ParcelaId is null) { Erro("ZONA_EM_FALTA", "Indique a província ou a parcela."); continue; }
            if (x.Provincia is { } pv && !Enum.IsDefined(pv)) { Erro("PROVINCIA_INVALIDA", "Província desconhecida."); continue; }
            if (x.ParcelaId is { } pid && await parcelas.GetByIdAsync(pid, ct) is null) { Erro("PARCELA_DESCONHECIDA", "Parcela não encontrada."); continue; }
            if (!vistos.Add(id) || await repo.GetIndiceAsync(id, ct) is not null) { existentes++; continue; }
            await repo.AddIndiceAsync(new IndiceVegetacao
            {
                IdExterno = id, Indice = "NDVI", Data = x.Data, Valor = x.Valor, Anomalia = x.Anomalia, ResolucaoMetros = x.ResolucaoMetros,
                Provincia = x.Provincia, ParcelaId = x.ParcelaId, RecebidoEm = clock.AgoraUtc
            }, ct);
            novos++;
        }
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberIndiceVegetacao, EntidadesAuditoria.Observacao, null,
            $"GGPEN NDVI: {itens.Count} recebidos. Antes: {existentes} já existiam. Depois: {novos} novos, {erros.Count} recusados.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new RecepcaoGgpenResponse(itens.Count, novos, existentes, erros);
    }

    public async Task<IReadOnlyList<IndiceVegetacaoResponse>> IndicesAsync(Guid? parcelaId, Provincia? provincia, DateOnly? de, DateOnly? ate, CancellationToken ct) =>
        (await repo.ListIndicesAsync(parcelaId, provincia, de, ate, ct)).Select(i => new IndiceVegetacaoResponse(i.Id, i.IdExterno, i.Indice, i.Data, i.Valor,
            i.Anomalia, i.ResolucaoMetros, i.Provincia, i.ParcelaId, i.Fonte, i.RecebidoEm, NotaNdvi)).ToList();

    public async Task<RecepcaoGgpenResponse> RegistarAreasAsync(AreasAgricolasRequest request, CancellationToken ct)
    {
        var itens = Validar(request?.Itens);
        int novos = 0, existentes = 0;
        var erros = new List<string>();
        var vistos = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < itens.Count; i++)
        {
            var x = itens[i];
            void Erro(string codigo, string m) => erros.Add($"itens[{i}]: {codigo}: {m}");
            var id = x.IdExterno?.Trim() ?? "";
            if (id.Length is 0 or > 100) { Erro("ID_EXTERNO_INVALIDO", "idExterno obrigatório (até 100 caracteres)."); continue; }
            if (string.IsNullOrWhiteSpace(x.Nome) || x.Nome.Length > 200 || string.IsNullOrWhiteSpace(x.UsoSolo) || x.UsoSolo.Length > 100)
            { Erro("AREA_INVALIDA", "Nome (até 200) e uso do solo (até 100) obrigatórios."); continue; }
            if (!Enum.IsDefined(x.Provincia)) { Erro("PROVINCIA_INVALIDA", "Província desconhecida."); continue; }
            if (x.LatitudeMin >= x.LatitudeMax || x.LongitudeMin >= x.LongitudeMax || x.LatitudeMin < -19 || x.LatitudeMax > -4
                || x.LongitudeMin < 11 || x.LongitudeMax > 25)
            { Erro("LIMITES_INVALIDOS", "Rectângulo inválido ou fora de Angola (latitude -19 a -4, longitude 11 a 25)."); continue; }
            if (!vistos.Add(id) || await repo.GetAreaAsync(id, ct) is not null) { existentes++; continue; }
            await repo.AddAreaAsync(new AreaAgricola
            {
                IdExterno = id, Nome = x.Nome.Trim(), Provincia = x.Provincia, UsoSolo = x.UsoSolo.Trim(), LatitudeMin = x.LatitudeMin,
                LatitudeMax = x.LatitudeMax, LongitudeMin = x.LongitudeMin, LongitudeMax = x.LongitudeMax, RecebidoEm = clock.AgoraUtc
            }, ct);
            novos++;
        }
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberAreaAgricola, EntidadesAuditoria.Observacao, null,
            $"GGPEN áreas agrícolas: {itens.Count} recebidas. Antes: {existentes} já existiam. Depois: {novos} novas, {erros.Count} recusadas.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new RecepcaoGgpenResponse(itens.Count, novos, existentes, erros);
    }

    public async Task<IReadOnlyList<AreaAgricolaResponse>> AreasAsync(Provincia? provincia, CancellationToken ct) =>
        (await repo.ListAreasAsync(provincia, ct)).Select(a => new AreaAgricolaResponse(a.Id, a.IdExterno, a.Nome, a.Provincia, a.UsoSolo,
            a.LatitudeMin, a.LatitudeMax, a.LongitudeMin, a.LongitudeMax, a.Fonte, a.RecebidoEm)).ToList();

    public async Task<string?> AvisoAreaAgricolaAsync(Localizacao localizacao, CancellationToken ct)
    {
        var areas = await repo.ListAreasAsync(localizacao.Provincia, ct);
        if (areas.Count == 0) return null; // sem delimitação do GGPEN nesta província: nada a dizer
        var (lat, lon, _) = FonteChuvaService.PontoDaLavra(localizacao);
        if (areas.Any(a => lat >= a.LatitudeMin && lat <= a.LatitudeMax && lon >= a.LongitudeMin && lon <= a.LongitudeMax)) return null;
        return $"{ForaDeAreaAgricola}: o ponto da lavra ({lat:0.####}, {lon:0.####}) não cai em nenhuma das {areas.Count} áreas agrícolas " +
               "delimitadas pelo GGPEN nesta província. Não bloqueia: confirme a localização.";
    }

    public async Task<IReadOnlyList<TemperaturaResponse>> TemperaturasAsync(Guid estacaoId, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        var a = ate ?? clock.Hoje;
        var d = de ?? a.AddDays(-30);
        if (a < d || a.DayNumber - d.DayNumber > 366) throw new ValidacaoException("PERIODO_INVALIDO", "ate", "Período inválido (até 366 dias).");
        return (await repo.ListTemperaturasAsync(estacaoId, d, a, ct)).Select(t => new TemperaturaResponse(t.Data, t.MinimaC, t.MaximaC, t.RecebidaEm)).ToList();
    }

    private static IReadOnlyList<T> Validar<T>(IReadOnlyList<T>? itens)
    {
        if (itens is null || itens.Count == 0) throw new ValidacaoException("SEM_ITENS", "itens", "Envie pelo menos um item.");
        if (itens.Count > MaxItens) throw new ValidacaoException("ITENS_DEMAIS", "itens", $"No máximo {MaxItens} itens por pedido.");
        return itens;
    }
}
