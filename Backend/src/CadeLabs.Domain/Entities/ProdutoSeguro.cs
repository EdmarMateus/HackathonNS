using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Produto versionado: cultura, região e limite de aprovação. Capital, prémio, período e tabela de indemnizações vêm dos parâmetros
/// do Anexo A (ver RegrasSeguro) e ficam gravados em cada apólice.
/// </summary>
public class ProdutoSeguro : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Cultura Cultura { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>1, 2, 3… dentro do mesmo produto raiz. Editar = criar nova versão.</summary>
    public int Versao { get; set; } = 1;
    /// <summary>Id da versão 1. Nulo nos produtos criados antes do versionamento (a raiz é o próprio Id).</summary>
    public Guid? ProdutoRaizId { get; set; }
    public string? MotivoAlteracao { get; set; }
    public string? CriadoPor { get; set; }
    /// <summary>Indemnizações acima deste valor (AOA) precisam de autorização de um funcionário.</summary>
    public decimal LimiteAutorizacaoAutomatica { get; set; } = 1_000_000m;

    /// <summary>Região climática onde esta versão se aplica ("R5"); vazio = todas as regiões (produto nacional).</summary>
    public string RegiaoCodigo { get; set; } = string.Empty;
    /// <summary>Riscos cobertos. O produto do piloto cobre seca e excesso (Anexo A.1); os outros valores são de produtos antigos.</summary>
    public RiscoCoberto Risco { get; set; } = RiscoCoberto.SecaEExcesso;
    /// <summary>Campanha a que o produto se aplica ("2026/2027"); vazio = qualquer campanha.</summary>
    public string Campanha { get; set; } = string.Empty;

    public Guid RaizId => ProdutoRaizId ?? Id;
}
