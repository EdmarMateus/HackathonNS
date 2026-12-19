using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Tipo">"ESTACAO" ou "CHIRPS_GRADE".</param>
/// <param name="Demo">Estação de exemplo (não é real): mostrar "Estação de exemplo".</param>
/// <param name="Virtual">Série estimada, não medida (sufixo VS).</param>
/// <param name="Simulada">Os dados desta fonte são simulados (fonte "Simulada" ou estação de exemplo).</param>
public record EstacaoResponse(
    Guid Id,
    string Nome,
    Provincia Provincia,
    string ProvinciaNome,
    double Latitude,
    double Longitude,
    OrigemDados Fonte,
    string? Codigo = null,
    string Tipo = "ESTACAO",
    bool Demo = false,
    bool Simulada = false,
    string? RegiaoCodigo = null,
    string? RegiaoNome = null,
    bool Virtual = false);

public record ImportacaoEstacoesResponse(int Lidas, int Criadas, int Actualizadas, IReadOnlyList<ErroImportacaoResponse> Erros, string Nota);

public record ErroImportacaoResponse(int Linha, string Motivo);
