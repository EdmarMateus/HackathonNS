namespace CadeLabs.Application.Models;

/// <summary>
/// Contrato observacao_v1: a única forma em que os services vêem uma observação de chuva.
/// Cada adaptador (ficheiro, simulado e, mais tarde, CHIRPS, IMERG, TAMSAT ou ERA5) traduz a sua fonte para este formato.
/// </summary>
/// <param name="Fonte">Código da <c>FonteDados</c> (ex.: "CHIRPS").</param>
/// <param name="Local">Código do <c>LocalObservacao</c>.</param>
/// <param name="Milimetros">Chuva acumulada no período, em mm. Nulo = em falta (nunca zero).</param>
/// <param name="Linha">Linha do ficheiro de origem, para as mensagens de erro (nulo fora de ficheiros).</param>
public record ObservacaoV1(string Fonte, string Versao, string Local, DateOnly Inicio, DateOnly Fim, decimal? Milimetros, int? Linha = null)
{
    public const string Contrato = "observacao_v1";
}

/// <summary>Resultado de ler um ficheiro: as observações válidas e os erros por campo ("linha 3: mm").</summary>
public record LeituraObservacoes(IReadOnlyList<ObservacaoV1> Observacoes, IReadOnlyDictionary<string, string[]> Erros);
