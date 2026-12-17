namespace CadeLabs.Application.Interfaces;

/// <summary>Contador sem condições de corrida por tipo e ano (A1). As referências legíveis atribuem-se sozinhas na gravação; isto é
/// para os números que o serviço precisa antes de gravar (ex.: a referência de pagamento de 9 dígitos do prémio).</summary>
public interface IGeradorReferencias
{
    Task<long> ProximoAsync(string tipo, int ano, long piso, CancellationToken ct);
}
