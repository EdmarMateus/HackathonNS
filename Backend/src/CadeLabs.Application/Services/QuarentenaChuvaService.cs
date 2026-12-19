using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Leituras negativas ou acima do máximo diário (A.7): não contam para o índice até o INAMET as confirmar.</summary>
public interface IQuarentenaChuvaService
{
    Task<IReadOnlyList<LeituraQuarentenaResponse>> ListAsync(CancellationToken ct);
    /// <summary>Confirmar faz a leitura contar; não confirmar apaga-a (o dia fica em falta).</summary>
    Task DecidirAsync(Guid id, DecisaoQuarentenaRequest request, CancellationToken ct);
}

public class QuarentenaChuvaService(IObservacaoChuvaRepository leituras, IEstacaoMeteorologicaRepository estacoes, IAuditoriaService auditoria, IUnitOfWork unitOfWork) : IQuarentenaChuvaService
{
    public async Task<IReadOnlyList<LeituraQuarentenaResponse>> ListAsync(CancellationToken ct)
    {
        var r = new List<LeituraQuarentenaResponse>();
        foreach (var o in await leituras.ListQuarentenaAsync(null, ct))
        {
            var e = await estacoes.GetByIdAsync(o.EstacaoId, ct);
            r.Add(new(o.Id, o.EstacaoId, e?.Nome ?? "", o.Data, o.Milimetros, o.RecebidoEm, e?.Virtual ?? false));
        }
        return r;
    }

    public async Task DecidirAsync(Guid id, DecisaoQuarentenaRequest request, CancellationToken ct)
    {
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length < 5) throw new ValidacaoException(EventoSinistroService.MotivoObrigatorio, "motivo", "Explique a decisão (pelo menos 5 caracteres).");
        var o = await leituras.GetByIdAsync(id, ct);
        if (o is not { EmQuarentena: true }) throw new NotFoundException("Leitura em quarentena não encontrada.");
        if (request.Confirmar && o.Milimetros < 0m) throw new ValidacaoException("CHUVA_INVALIDA", "confirmar", "Uma chuva negativa não se pode confirmar.");
        if (request.Confirmar) o.EmQuarentena = false; else leituras.Remove(o);
        await auditoria.RegistarAsync(AccoesAuditoria.QuarentenaChuva, EntidadesAuditoria.Estacao, o.EstacaoId,
            $"Leitura de {o.Data:yyyy-MM-dd} ({o.Milimetros.ToMm()}) {(request.Confirmar ? "confirmada: passa a contar" : "apagada: o dia fica em falta")}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
