using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Como a fonte mede a chuva.</summary>
public enum TipoFonteDados
{
    [Description("Estação meteorológica")] Estacao = 1,
    [Description("Grelha de satélite")] Grelha = 2,
    [Description("Reanálise")] Reanalise = 3
}

/// <summary>
/// Para que serve a fonte numa região. Quem decide é a primeira fonte activa com papel Principal (por prioridade);
/// Contingência substitui-a quando falta o valor. Sombra é ingerida e comparada, mas nunca entra nas decisões.
/// Desactivada não entra em nada (fica para histórico).
/// </summary>
public enum PapelFonte
{
    [Description("Principal")] Principal = 1,
    [Description("Confirmação")] Confirmacao = 2,
    [Description("Comparação/contingência")] Contingencia = 3,
    [Description("Sombra")] Sombra = 4,
    [Description("Desactivada")] Desactivada = 5
}

/// <summary>
/// Ciclo de vida de uma fonte (regra 19): entra em Quarentena, passa a Sombra (calcula-se ao lado, não decide),
/// Provisoria (decide enquanto não houver homologação) e Homologada (critérios medidos e motivo registado).
/// </summary>
public enum EstadoFonte
{
    [Description("Quarentena")] Quarentena = 1,
    [Description("Sombra")] Sombra = 2,
    [Description("Provisória")] Provisoria = 3,
    [Description("Homologada")] Homologada = 4
}

/// <summary>Estado de uma versão publicada do conjunto de dados (ex.: CHIRPS preliminar vs final).</summary>
public enum EstadoVersao
{
    [Description("Preliminar")] Preliminar = 1,
    [Description("Final")] Final = 2
}

public enum TipoLocalObservacao
{
    [Description("Estação")] Estacao = 1,
    [Description("Célula de grelha")] Celula = 2
}

/// <summary>
/// Período a que se refere um valor. Pêntada: dias 1–5, 6–10, 11–15, 16–20, 21–25 e 26 ao fim do mês.
/// Década: dias 1–10, 11–20 e 21 ao fim do mês.
/// </summary>
public enum Granularidade
{
    [Description("Diária")] Diaria = 1,
    [Description("Pêntada")] Pentada = 2,
    [Description("Década")] Decada = 3,
    /// <summary>Mês civil. Só para o teste de consistência do risco (CHIRPS mensal); nunca decide janelas.</summary>
    [Description("Mensal")] Mensal = 4
}

/// <summary>Qualidade de uma observação. EmFalta tem sempre Milimetros nulo (nunca zero).</summary>
public enum QualidadeObservacao
{
    [Description("Actualizado")] Actualizado = 1,
    [Description("Preliminar")] Preliminar = 2,
    [Description("Atrasado")] Atrasado = 3,
    [Description("Em falta")] EmFalta = 4,
    [Description("Divergente")] Divergente = 5,
    /// <summary>Valor gravado como veio, mas com suspeita (ex.: zero numa sequência longa na época das chuvas, possível falta
    /// codificada como zero). Não entra na normal nem no backtest sem decisão registada.</summary>
    [Description("Suspeito")] Suspeito = 6
}

/// <summary>Como se corrige o viés de uma fonte numa região. Só FactorMultiplicativo está implementado.</summary>
public enum MetodoCalibracao
{
    [Description("Nenhuma")] Nenhuma = 1,
    [Description("Factor multiplicativo")] FactorMultiplicativo = 2,
    [Description("Mapeamento por quantis")] MapeamentoPorQuantis = 3
}

/// <summary>Uma calibração em Rascunho não se aplica a observações; só a Homologada.</summary>
public enum EstadoCalibracao
{
    [Description("Rascunho")] Rascunho = 1,
    [Description("Homologada")] Homologada = 2
}
