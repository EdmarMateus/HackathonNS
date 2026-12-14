using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Diferenca">A − B em mm, quando as duas fontes têm valor.</param>
public record LinhaComparacaoResponse(string LocalCodigo, DateOnly Inicio, DateOnly Fim, decimal? MilimetrosA, decimal? MilimetrosB, decimal? Diferenca);

/// <param name="ViesMedio">Média de A − B, em mm (1 casa).</param>
/// <param name="Correlacao">Pearson (4 casas); nula com menos de 3 pares.</param>
public record ResumoComparacaoResponse(int Pentadas, int PentadasComparadas, int PentadasEmFalta, decimal? ViesMedio, double? Correlacao,
    decimal? EamMm, decimal? RmseMm, decimal CompletudePct);

/// <param name="Metodo">Como se calculou, para a cadeia de explicação.</param>
/// <param name="Explicacao">Resumo em texto simples.</param>
public record ComparacaoFontesResponse(
    string FonteA,
    string FonteB,
    RegiaoClimatica Regiao,
    DateOnly Inicio,
    DateOnly Fim,
    IReadOnlyList<string> Locais,
    IReadOnlyList<LinhaComparacaoResponse> Linhas,
    ResumoComparacaoResponse Resumo,
    string Metodo,
    string Explicacao);
