namespace CadeLabs.Application.DTOs.Response;

/// <param name="Tipo">"ESTACAO" ou "CHIRPS_GRADE".</param>
/// <param name="Id">Id da estação/célula na BD; nulo numa célula da grelha ainda não usada.</param>
/// <param name="Precisao">"exacta" (coordenadas da lavra) ou "aproximada" (centro da província).</param>
/// <param name="Descricao">"estação INAMET Lubango, a 7 km" / "grelha de satélite CHIRPS, célula de cerca de 5 km".</param>
/// <param name="Demo">Estação de exemplo (não é real).</param>
public record FonteChuvaResponse(
    string Tipo,
    Guid? Id,
    string Codigo,
    string Nome,
    double DistanciaKm,
    string Precisao,
    string Descricao,
    bool Demo,
    string RegiaoCodigo,
    string RegiaoNome);

public record RegiaoResponse(string Codigo, string Nome, string InicioEpoca, string FimEpoca, string Nota);
