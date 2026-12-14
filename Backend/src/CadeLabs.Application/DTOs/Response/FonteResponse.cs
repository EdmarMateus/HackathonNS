using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Resumo">Frase simples: "CHIRPS v3 · Principal · Provisória · activa".</param>
public record FonteResponse(
    Guid Id,
    string Codigo,
    string Nome,
    TipoFonteDados Tipo,
    PapelFonte Papel,
    EstadoFonte Estado,
    bool Activa,
    Granularidade ResolucaoTemporal,
    string? Licenca,
    string? CustoNota,
    string? Justificacao,
    string TipoAdapter,
    string? ConfigJson,
    string Resumo);

/// <param name="Efectiva">Esta fonte é a que está a servir este papel nesta província (primeira elegível por prioridade).</param>
public record AtribuicaoFonteResponse(
    Guid Id,
    RegiaoClimatica RegiaoClimatica,
    string RegiaoNome,
    Provincia Provincia,
    string ProvinciaNome,
    Guid FonteDadosId,
    string FonteCodigo,
    string FonteNome,
    PapelFonte Papel,
    int Prioridade,
    bool Efectiva,
    bool RegiaoValidada,
    string Nota);
