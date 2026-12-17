using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Linhas">Linhas de dados (sem o cabeçalho).</param>
public record FicheiroPreviaResponse(string Nome, string Hash, int Linhas, long TamanhoBytes, UsoPermitido Licenca);

public record PeriodoPreviaResponse(DateOnly Inicio, DateOnly Fim, int Dias);

/// <param name="Id">Nulo enquanto o local não existe (cria-se ao aceitar).</param>
/// <param name="CriadoAgora">Verdadeiro se o local não existia: é criado ao aceitar.</param>
/// <param name="CoordenadasAproximadas">Centroide da província: as distâncias a parcelas não usam este local até alguém confirmar onde está.</param>
public record LocalPreviaResponse(Guid? Id, string Codigo, string Nome, Provincia Provincia, string Municipio, double Latitude, double Longitude,
    bool CriadoAgora, bool CoordenadasAproximadas, OrigemCoordenadas OrigemCoordenadas, EstadoLocalObservacao Estado);

/// <param name="EmFalta">Dias com a célula vazia ou um código de falta (nunca contam como zero).</param>
/// <param name="DuplicadasIgnoradas">Dias que já estavam gravados com o mesmo valor (não se gravam de novo).</param>
/// <param name="ConflitosEmQuarentena">Dias já gravados com outro valor: vão para a quarentena (GET /qualidade/conflitos).</param>
/// <param name="Lacunas">Dias do período sem linha ou sem valor.</param>
public record ResumoPreviaResponse(int Linhas, int Validas, int Suspeitas, int Rejeitadas, int EmFalta, int DuplicadasIgnoradas,
    int ConflitosEmQuarentena, int Lacunas);

/// <param name="EstadoEstimado">Estado da província depois de aceitar, supondo a estação validada. Estimativa: a cobertura real é recalculada depois.</param>
public record CoberturaProvinciaResponse(Provincia Provincia, string ProvinciaNome, EstadoCobertura EstadoActual, string CorTokenActual,
    EstadoCobertura EstadoEstimado, string CorTokenEstimado, string Explicacao);

/// <summary>
/// Prévia de um ficheiro (POST /ficheiros-dados): nada foi gravado nas observações. Aceitar: POST /lotes/{loteId}/aceitar;
/// rejeitar: POST /lotes/{loteId}/rejeitar. A prévia expira em ExpiraEm.
/// </summary>
/// <param name="JaImportado">O mesmo ficheiro já foi aceite para este local: aceitar não tem efeito.</param>
/// <param name="PodeAceitar">Falso se houver erros (ver Erros): o lote fica em quarentena.</param>
/// <param name="Formato">"nossa_estacao_csv" (com a coluna da estação), "nossa_serie_csv" (só data e precipitação) ou "mapeamento".</param>
public record PreviaFicheiroDadosResponse(
    Guid LoteId,
    EstadoLote EstadoLote,
    bool JaImportado,
    bool PodeAceitar,
    DateTime ExpiraEm,
    string Formato,
    Guid FonteId,
    string FonteCodigo,
    FicheiroPreviaResponse Ficheiro,
    PeriodoPreviaResponse? Periodo,
    LocalPreviaResponse Local,
    ResumoPreviaResponse Resumo,
    IReadOnlyList<string> Avisos,
    IReadOnlyList<string> Erros,
    CoberturaProvinciaResponse CoberturaProvincia);
