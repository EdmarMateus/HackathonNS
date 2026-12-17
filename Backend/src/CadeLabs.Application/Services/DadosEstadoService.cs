using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IDadosEstadoService
{
    Task<DadosEstadoResponse> EstadoAsync(CancellationToken ct);
}

/// <summary>
/// Estado dos dados por fonte (fecho dos dados, D2): última ingestão, frescura, saúde (qualidade e completude), cobertura e estado
/// da calibração. Só leitura: junta o que o pipeline único já calculou.
/// </summary>
public class DadosEstadoService(
    IFonteDadosRepository fontes,
    IQualidadeDadosService qualidade,
    IDadosQualidadeRepository repo,
    IParametroActuarialRepository parametros,
    IClock clock) : IDadosEstadoService
{
    public static readonly IReadOnlyList<string> Pipeline =
    [
        "1. receber (lote, pacote, ficheiro, importação em massa, adaptador)",
        "2. normalizar para observacao_v1 (unidade mm, códigos de falta, valor bruto e linha de origem guardados)",
        "3. validar o contrato e as regras de ingestão (versão, período, duplicados; conflitos entre pacotes em quarentena)",
        "4. aceitar e gravar (imutável; correcções em versão nova)",
        "5. qualidade: Valida, Suspeita ou Rejeitada (trabalho AvaliarQualidade)",
        "6. recalcular pêntadas e climatologia só com Valida (trabalhos RecalcularPentadas e RecalcularClimatologia)",
        "7. cobertura e saúde por estação e fonte (calculadas na consulta)",
        "8. calibração marcada como desactualizada até nova execução (POST /calibracao/executar)"
    ];

    public async Task<DadosEstadoResponse> EstadoAsync(CancellationToken ct)
    {
        var saude = (await qualidade.SaudeFontesAsync(ct)).ToDictionary(s => s.FonteDadosId);
        var ultimaCalibracao = await repo.UltimoTrabalhoConcluidoAsync(TipoTrabalho.Calibracao, ct);
        var frescuraDias = (int)((await parametros.GetByCodigoAsync(CodigosParametros.FrescuraDegradadaDias, ct))?.Valor ?? 5m);
        var totais = await repo.TotaisPorEstadoAsync(ct);
        var lista = (await fontes.ListAsync(ct)).OrderBy(f => f.Papel).ThenBy(f => f.Codigo).Select(f =>
        {
            var s = saude.GetValueOrDefault(f.Id);
            var frescura = s?.DiasSemDados is null ? "SemDados" : s.DiasSemDados > frescuraDias ? "Atrasada" : "Fresca";
            var calibracao = ultimaCalibracao is null ? "NuncaCalibrada"
                : s?.UltimaIngestao is { } u && u > ultimaCalibracao ? "Desactualizada" : "Actualizada";
            var estadoSaude = s?.Estado ?? SaudeDados.SemDados;
            return new EstadoFonteDadosResponse(f.Id, f.Codigo, f.Nome, f.Papel, f.Papel.GetDescription(), f.Estado, f.Activa, s?.UltimaIngestao,
                s?.DiasSemDados, frescura, estadoSaude, estadoSaude.GetDescription(), s?.CompletudePct ?? 0m, s?.Locais ?? 0, calibracao, s?.Motivos ?? []);
        }).ToList();
        return new DadosEstadoResponse(clock.AgoraUtc, Pipeline, totais.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            await repo.ContarConflitosAsync(EstadoConflitoObservacao.Pendente, ct), ultimaCalibracao, lista);
    }
}
