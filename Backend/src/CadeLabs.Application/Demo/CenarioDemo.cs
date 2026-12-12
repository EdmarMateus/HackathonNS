namespace CadeLabs.Application.Demo;

public enum CenarioDemo
{
    /// <summary>Apólice activa, seca na floração (44 mm) → indemnização de 230 000 AOA.</summary>
    A = 1,
    /// <summary>Apólice activa, chuva normal (112 mm na floração) → sem indemnização.</summary>
    B = 2,
    /// <summary>Pedido recusado pela elegibilidade.</summary>
    B2 = 3,
    /// <summary>Apólice activa cuja floração só tem 20 de 30 dias de chuva → suspensa por dados insuficientes + caso.</summary>
    C = 4
}

public enum VarianteRecusa
{
    CulturaSemProduto = 1,
    ForaDoPrazo = 2
}
