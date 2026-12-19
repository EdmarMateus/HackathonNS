using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Numero">IBAN (AO06…) ou telemóvel do Multicaixa Express. Espaços e o indicativo 244 são aceites.</param>
public record DefinirContaPagamentoRequest(TipoContaPagamento Tipo, string Numero);
