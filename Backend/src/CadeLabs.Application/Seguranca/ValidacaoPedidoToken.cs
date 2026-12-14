using CadeLabs.Application.DTOs.Request;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Seguranca;

public static class ValidacaoPedidoToken
{
    public const int MaxUtilizador = 100;

    public static void Validar(PedidoTokenRequest pedido)
    {
        var erros = new Dictionary<string, string[]>();
        var nome = pedido.Utilizador?.Trim() ?? string.Empty;
        if (nome.Length is 0 or > MaxUtilizador)
            erros["utilizador"] = [$"Indique o utilizador (1 a {MaxUtilizador} caracteres)."];
        if (!Enum.IsDefined(pedido.Perfil))
            erros["perfil"] = ["Perfil desconhecido."];
        if (pedido.Perfil == PerfilUtilizador.Cliente && pedido.AgricultorId is null)
            erros["agricultorId"] = ["O perfil Cliente exige o agricultorId."];
        if (pedido.Perfil != PerfilUtilizador.Cliente && pedido.AgricultorId is not null)
            erros["agricultorId"] = ["Só o perfil Cliente leva agricultorId."];
        if (erros.Count > 0)
            throw new ValidacaoException("PEDIDO_TOKEN_INVALIDO", "Pedido de token inválido.", erros);
    }
}
