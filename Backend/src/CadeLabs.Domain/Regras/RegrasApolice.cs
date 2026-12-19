namespace CadeLabs.Domain.Regras;

/// <summary>Uma apólice emitida não muda (Anexo A.4): só o estado e as datas do ciclo de vida. O resto é um endosso.</summary>
public static class RegrasApolice
{
    public const string Imutavel = "APOLICE_IMUTAVEL";
    public static readonly IReadOnlySet<string> CamposMutaveis =
        new HashSet<string> { "Estado", "MotivoRecusa", "DataActivacao", "UpdatedAt", "Referencia" };

    public static IReadOnlyList<string> Proibidas(IEnumerable<string> alteradas) => alteradas.Where(c => !CamposMutaveis.Contains(c)).ToList();
}
