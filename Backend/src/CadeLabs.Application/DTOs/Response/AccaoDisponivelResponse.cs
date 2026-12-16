namespace CadeLabs.Application.DTOs.Response;

/// <summary>
/// Uma acção que o utilizador actual pode fazer agora sobre o recurso (por estado, perfil e propriedade).
/// O front mostra só estes botões; o servidor continua a verificar tudo no pedido.
/// </summary>
public record AccaoDisponivelResponse(string Accao, string Rotulo, string Metodo, string Href);
