namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Pede a avaliação da campanha de uma apólice (Anexo A.5). A chuva vem sempre da série gravada da localização de referência, nunca do
/// pedido. Se o evento já existir, o pedido é ignorado e fica registado como duplicado.
/// </summary>
public record GerarEventoRequest(Guid ApoliceId);

/// <summary>Decisão do Operador: aprovar ou rejeitar, sempre com motivo.</summary>
public record DecisaoEventoRequest(bool Aprovar, string Motivo);

/// <summary>Confirmar (o INAMET garante o valor) ou apagar uma leitura em quarentena.</summary>
public record DecisaoQuarentenaRequest(bool Confirmar, string Motivo);
