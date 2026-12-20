using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Estado do adaptador de uma fonte externa.</summary>
public enum EstadoAdaptador
{
    [System.ComponentModel.Description("Ligado")] Ligado = 1,
    /// <summary>Adaptador pronto, mas ainda sem nenhum dado gravado.</summary>
    [System.ComponentModel.Description("Sem dados")] SemDados = 2,
    [System.ComponentModel.Description("Indisponível")] Indisponivel = 3
}

/// <param name="Registos">Dias gravados, com valor ou marcados em falta.</param>
/// <param name="CompletudePct">Dias com valor válido em % dos dias entre a primeira e a última data.</param>
public record EstacaoInametResponse(string Codigo, string Nome, Provincia? Provincia, string ProvinciaNome, bool Virtual,
    DateOnly Inicio, DateOnly UltimaData, int Registos, int DiasValidos, decimal CompletudePct);

public record FicheiroCamadaResponse(string Nome, string Sha256);

public record CoberturaCamadaResponse(string Provincia, decimal Valor, string Unidade);

/// <summary>Uma camada do GGPN, como está em Backend/dados/camadas_ggpn.json (gerado por tools/ggpen_prep.py).</summary>
/// <param name="Versao">Muda quando muda o conteúdo de algum dos ficheiros.</param>
public record CamadaGgpnResponse(string Codigo, string Nome, string Uso, string Versao, IReadOnlyList<FicheiroCamadaResponse> Ficheiros,
    IReadOnlyList<CoberturaCamadaResponse> Cobertura, string? Nota);

/// <param name="UltimaExtraccao">Última ingestão gravada na base; nula se não houver nenhuma.</param>
/// <param name="Serie">Série pré-processada que o cálculo usa, se houver (versão e anos).</param>
public record FonteExternaResponse(string Codigo, string Nome, string Papel, string ParaQueServe, EstadoAdaptador Estado, string EstadoNome,
    DateTime? UltimaExtraccao, string? Serie, string Detalhe);

/// <summary>GET /dados/fontes: o que cada fonte entregou e para que serve. Só leitura.</summary>
public record FontesDeDadosResponse(IReadOnlyList<EstacaoInametResponse> Inamet, IReadOnlyList<CamadaGgpnResponse> Ggpn,
    IReadOnlyList<FonteExternaResponse> Externas, DateTime CalculadoEm);

/// <summary>Chuva acumulada no período de cobertura que começa em <paramref name="Ano"/>; nula quando o ano não tem dados que cheguem.</summary>
public record AcumuladoFontesResponse(int Ano, decimal? InametMm, decimal? ChirpsMm);

/// <summary>INAMET × CHIRPS numa estação (A.2 passo 6). PE em % do capital; a diferença é relativa à PE do INAMET.</summary>
public record InametChirpsResponse(string Codigo, string Nome, bool Virtual, Cultura Cultura, string CulturaNome, string Periodo,
    IReadOnlyList<AcumuladoFontesResponse> Anos, decimal? PeInametPct, decimal? PeChirpsPct, decimal? DiferencaPePct, decimal DiferencaPeMaxPct,
    EstadoConfirmacaoFontes Estado, string Texto);

/// <summary>Resultado da comparação das duas perdas esperadas.</summary>
public enum EstadoConfirmacaoFontes
{
    [System.ComponentModel.Description("Consistentes")] Consistentes = 1,
    [System.ComponentModel.Description("Divergentes")] Divergentes = 2,
    [System.ComponentModel.Description("Sem comparação")] SemComparacao = 3
}
