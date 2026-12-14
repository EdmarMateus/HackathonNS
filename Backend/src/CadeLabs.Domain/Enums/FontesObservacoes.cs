using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Como a fonte mede a chuva.</summary>
public enum TipoFonteDados
{
    [Description("Estação meteorológica")] Estacao = 1,
    [Description("Grelha de satélite")] Grelha = 2,
    [Description("Reanálise")] Reanalise = 3
}

/// <summary>Para que serve a fonte numa região. Quem decide é a primeira fonte activa com papel Principal (por prioridade).</summary>
public enum PapelFonte
{
    [Description("Principal")] Principal = 1,
    [Description("Confirmação")] Confirmacao = 2,
    [Description("Contingência")] Contingencia = 3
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

/// <summary>Período a que se refere um valor. Pêntada: dias 1–5, 6–10, 11–15, 16–20, 21–25 e 26 ao fim do mês.</summary>
public enum Granularidade
{
    [Description("Diária")] Diaria = 1,
    [Description("Pêntada")] Pentada = 2
}

/// <summary>Qualidade de uma observação. EmFalta tem sempre Milimetros nulo (nunca zero).</summary>
public enum QualidadeObservacao
{
    [Description("Actualizado")] Actualizado = 1,
    [Description("Preliminar")] Preliminar = 2,
    [Description("Atrasado")] Atrasado = 3,
    [Description("Em falta")] EmFalta = 4,
    [Description("Divergente")] Divergente = 5
}
