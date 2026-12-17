using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <param name="Pedidos">Pedidos à fonte externa feitos neste ciclo (no máximo FontesExternas:Era5MaxPedidosPorCiclo).</param>
public record CicloFonteExternaResponse(string Fonte, int Pontos, int Pedidos, int Gravadas, int JaExistentes, IReadOnlyList<string> Erros);

public interface IActualizacaoFontesExternasService
{
    /// <summary>Um ciclo do worker do ERA5: um pedido por ponto das apólices activas, pelo pipeline único (D2), origemDados "real".</summary>
    Task<CicloFonteExternaResponse?> CicloEra5Async(CancellationToken ct);
}

/// <summary>
/// Actualização periódica das fontes externas (fecho dos dados, D7). Só lê as fontes activas cujo adaptador é o do ERA5 (sem
/// nomes de fonte no código: pela chave do adaptador). Pontos: os locais de observação das apólices activas.
/// </summary>
public class ActualizacaoFontesExternasService(
    IFonteDadosRepository fontes,
    IApoliceRepository apolices,
    IFonteChuvaService fonteChuva,
    IObservacaoService observacoes,
    OpcoesFontesExternas opcoes,
    IClock clock) : IActualizacaoFontesExternasService
{
    public const string AdaptadorEra5 = "Era5OpenMeteo";

    public async Task<CicloFonteExternaResponse?> CicloEra5Async(CancellationToken ct)
    {
        var fonte = (await fontes.ListAsync(ct)).FirstOrDefault(f => f.Activa && f.TipoAdapter == AdaptadorEra5);
        if (fonte is null) return null;
        var hoje = clock.Hoje;
        var (inicio, fim) = (hoje.AddDays(-Math.Clamp(opcoes.Era5DiasParaTras, 1, 366)), hoje.AddDays(-1));
        var pontos = new Dictionary<Guid, Domain.Entities.LocalObservacao>();
        foreach (var a in (await apolices.ListAsync(null, ct)).Where(a => a.Estado == EstadoApolice.Activa && a.EstacaoId is not null))
            if (await fonteChuva.LocalDeObservacaoAsync(a.EstacaoId!.Value, ct) is { } local)
                pontos.TryAdd(local.Id, local);

        int pedidos = 0, gravadas = 0, existentes = 0;
        var erros = new List<string>();
        foreach (var local in pontos.Values.OrderBy(l => l.Codigo))
        {
            if (pedidos >= Math.Max(0, opcoes.Era5MaxPedidosPorCiclo)) { erros.Add($"Limite de {opcoes.Era5MaxPedidosPorCiclo} pedidos por ciclo: restantes no próximo."); break; }
            pedidos++;
            try
            {
                var r = await observacoes.IngerirDaFonteAsync(fonte.Id, local.Id, inicio, fim, null, null, ct);
                gravadas += r.Gravadas;
                existentes += r.JaExistentes;
            }
            catch (DomainException e) { erros.Add($"{local.Codigo}: {e.Message}"); }
        }
        return new CicloFonteExternaResponse(fonte.Codigo, pontos.Count, pedidos, gravadas, existentes, erros);
    }
}
