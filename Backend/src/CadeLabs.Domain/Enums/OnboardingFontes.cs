using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>
/// Ciclo de um lote de dados entregue por uma fonte. Recebido → EmQuarentena (guardado, ainda não lido) → Validado
/// (o mapeamento corre sem erros) → Aceite (observações escritas, fonte em sombra) → Revertido (observações apagadas).
/// Rejeitado: alguém decidiu não o usar.
/// </summary>
public enum EstadoLote
{
    [Description("Recebido")] Recebido = 1,
    [Description("Em quarentena")] EmQuarentena = 2,
    [Description("Validado")] Validado = 3,
    [Description("Rejeitado")] Rejeitado = 4,
    [Description("Aceite")] Aceite = 5,
    [Description("Revertido")] Revertido = 6
}

/// <summary>
/// Ciclo de um pacote de ficheiros. Recebido → Validado (cada ficheiro tem relatório; os com erro ficam em quarentena)
/// → Aceite (só os ficheiros validados foram gravados).
/// </summary>
public enum EstadoPacote
{
    [Description("Recebido")] Recebido = 1,
    [Description("Validado")] Validado = 2,
    [Description("Aceite")] Aceite = 3
}

/// <summary>Como o ficheiro de um lote se lê. Canonico: já vem no contrato observacao_v1 (ex.: saída de um extractor).</summary>
public enum FormatoMapeamento
{
    [Description("CSV")] Csv = 1,
    [Description("JSON")] Json = 2,
    [Description("Canónico (observacao_v1)")] Canonico = 3
}

public enum EstadoMapeamento
{
    [Description("Rascunho")] Rascunho = 1,
    [Description("Homologado")] Homologado = 2
}

/// <summary>Estado de um local de observação. Uma estação nova chega PorValidar até alguém confirmar onde está.</summary>
public enum EstadoLocalObservacao
{
    [Description("Por validar")] PorValidar = 1,
    [Description("Validado")] Validado = 2,
    /// <summary>Suspensa pelo Gestor (motivo registado): os dados ficam, mas a estação não deve decidir pagamentos.</summary>
    [Description("Suspensa")] Suspensa = 3,
    /// <summary>Fundida noutra estação (duplicado): ver LocalObservacao.FundidaEmId.</summary>
    [Description("Fundida")] Fundida = 4
}

/// <summary>A que se aplica um parâmetro actuarial: a tudo, a um produto ou a uma região (EscopoId diz qual).</summary>
public enum EscopoParametro
{
    [Description("Global")] Global = 1,
    [Description("Produto")] Produto = 2,
    [Description("Região")] Regiao = 3
}

/// <summary>
/// Maturidade de um parâmetro actuarial. Ilustrativo: só para demonstração. Provisorio: valor de partida, a confirmar pela NOSSA.
/// Calibrado: medido com dados e método registados. Oficial: aprovado pela NOSSA.
/// </summary>
public enum EstadoParametro
{
    [Description("Ilustrativo")] Ilustrativo = 1,
    [Description("Provisório")] Provisorio = 2,
    [Description("Calibrado")] Calibrado = 3,
    [Description("Oficial")] Oficial = 4
}

/// <summary>
/// Contra quê se mediu a margem de uma fonte. EstacaoINAMET: estações (referência medida no solo) → erro.
/// EntreFontes: outra fonte estimada → discordância, não erro.
/// </summary>
public enum ReferenciaMargem
{
    [Description("Estação INAMET")] EstacaoINAMET = 1,
    [Description("Entre fontes")] EntreFontes = 2
}

public enum EstadoMargem
{
    [Description("Proposta")] Proposta = 1,
    [Description("Homologada")] Homologada = 2
}
