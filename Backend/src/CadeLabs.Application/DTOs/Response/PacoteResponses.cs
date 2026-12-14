using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Um ficheiro do pacote: onde estava, a província lida do nome da pasta (nunca do conteúdo) e o lote criado.</summary>
public record FicheiroPacoteResponse(string Caminho, string Pasta, Provincia? Provincia, Guid LoteId, string HashSha256);

/// <param name="Ignorados">Ficheiros do pedido que não são CSV (só na resposta à recepção).</param>
/// <param name="Resumo">Último resumo (validação ou aceitação): por ficheiro, a estação, o período, a completude e os alertas.</param>
public record PacoteResponse(Guid Id, Guid FonteDadosId, string FonteCodigo, Guid MapeamentoId, string Nome, string HashSha256,
    DateTime RecebidoEm, string RecebidoPor, EstadoPacote Estado, IReadOnlyList<FicheiroPacoteResponse> Ficheiros,
    IReadOnlyList<string> Ignorados, TrabalhoResponse? Trabalho, JsonElement? Resumo, bool Novo);
