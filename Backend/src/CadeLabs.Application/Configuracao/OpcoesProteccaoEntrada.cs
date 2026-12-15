namespace CadeLabs.Application.Configuracao;

/// <summary>Protecção contra abuso nas contas (secção "Autenticacao:Proteccao"). Valores por omissão do P13b.</summary>
public class OpcoesProteccaoEntrada
{
    /// <summary>Falhas seguidas que provocam um bloqueio temporário.</summary>
    public int FalhasPorBloqueio { get; set; } = 5;
    /// <summary>Duração de cada bloqueio, crescente; depois do último repete o último.</summary>
    public int[] MinutosBloqueio { get; set; } = [1, 5, 15];
    /// <summary>Pedidos por minuto e por conta (email) em /auth/entrar e /auth/registar, com qualquer resultado.</summary>
    public int PedidosPorContaPorMinuto { get; set; } = 10;
}
