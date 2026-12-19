namespace CadeLabs.Domain.Regras;

/// <summary>Uma versão publicada do produto não muda: editar = nova versão. Só se pode desactivar e ligar à raiz.</summary>
public static class RegrasVersaoProduto
{
    public const string Imutavel = "VERSAO_PUBLICADA_IMUTAVEL";
    public static readonly IReadOnlySet<string> CamposMutaveis = new HashSet<string> { "Activo", "ProdutoRaizId", "UpdatedAt" };

    /// <summary>Propriedades alteradas que não podiam mudar numa versão publicada (vazio = permitido).</summary>
    public static IReadOnlyList<string> Proibidas(IEnumerable<string> alteradas) => alteradas.Where(c => !CamposMutaveis.Contains(c)).ToList();
}
