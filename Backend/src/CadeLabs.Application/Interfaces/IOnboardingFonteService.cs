using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Onboarding de uma fonte nova: receber o ficheiro como está, inspeccionar, corrigir o mapeamento, validar em seco,
/// aceitar (observações em sombra) e reverter. Nenhum passo conhece o nome da fonte nem o formato: tudo vem do mapeamento.
/// </summary>
public interface IOnboardingFonteService
{
    /// <summary>Guarda o original imutável (hash) e cria o lote EmQuarentena. O mesmo ficheiro para a mesma fonte devolve o mesmo lote.</summary>
    Task<LoteResponse> ReceberAsync(Guid fonteId, string nomeFicheiro, byte[] conteudo, CancellationToken ct);
    Task<IReadOnlyList<LoteResponse>> ListLotesAsync(Guid? fonteId, CancellationToken ct);
    Task<LoteResponse> GetLoteAsync(Guid id, CancellationToken ct);
    /// <summary>Detecta formato, colunas, datas, locais, unidade e códigos de falta; propõe um mapeamento Rascunho.</summary>
    Task<InspeccaoLoteResponse> InspeccionarAsync(Guid id, CancellationToken ct);
    /// <summary>Aplica o mapeamento em seco e devolve o relatório, sem escrever observações.</summary>
    Task<ValidacaoLoteResponse> ValidarAsync(Guid id, Guid? mapeamentoId, CancellationToken ct);
    /// <summary>Escreve as observações (contrato observacao_v1) ligadas ao lote, com a fonte em sombra nas províncias novas.</summary>
    Task<AceitacaoLoteResponse> AceitarAsync(Guid id, Guid? mapeamentoId, CancellationToken ct);
    /// <summary>Apaga só as observações deste lote, com auditoria.</summary>
    Task<LoteResponse> ReverterAsync(Guid id, MotivoRequest request, CancellationToken ct);
    Task<LoteResponse> RejeitarAsync(Guid id, MotivoRequest request, CancellationToken ct);

    Task<MapeamentoResponse> GetMapeamentoAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<MapeamentoResponse>> ListMapeamentosAsync(Guid fonteId, CancellationToken ct);
    /// <summary>Cria a versão seguinte do mapeamento (a anterior não muda).</summary>
    Task<MapeamentoResponse> CorrigirMapeamentoAsync(Guid id, CorrigirMapeamentoRequest request, CancellationToken ct);

    Task<IReadOnlyList<LocalObservacaoResponse>> ListLocaisAsync(EstadoLocalObservacao? estado, CancellationToken ct);
    /// <summary>Confirma uma estação Por validar (coordenadas e província opcionais), com motivo e auditoria.</summary>
    Task<LocalObservacaoResponse> ConfirmarLocalAsync(Guid id, ConfirmarLocalRequest request, CancellationToken ct);
}
