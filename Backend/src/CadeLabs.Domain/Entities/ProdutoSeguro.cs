using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class ProdutoSeguro : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Cultura Cultura { get; set; }
    /// <summary>Fracção do capital (0,042 = 4,2%).</summary>
    public decimal TaxaPremio { get; set; }
    /// <summary>Fracção sobre o prémio puro (0,28 = 28%).</summary>
    public decimal MargemPercentual { get; set; }
    /// <summary>Fracção sobre prémio puro + margem (0,03 = 3%).</summary>
    public decimal ImpostoPercentual { get; set; }
    public decimal CapitalPorHectare { get; set; }
    public int PrazoAdesaoDiasAposSementeira { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>1, 2, 3… dentro do mesmo produto raiz. Editar = criar nova versão.</summary>
    public int Versao { get; set; } = 1;
    /// <summary>Id da versão 1. Nulo nos produtos criados antes do versionamento (a raiz é o próprio Id).</summary>
    public Guid? ProdutoRaizId { get; set; }
    public string? MotivoAlteracao { get; set; }
    public string? CriadoPor { get; set; }
    /// <summary>Fracção mínima de dias com leitura para decidir uma fase (0,80 = 80%).</summary>
    public decimal MinimoCoberturaDadosPercentual { get; set; } = 0.80m;
    /// <summary>Indemnizações acima deste valor (AOA) precisam de autorização de um funcionário.</summary>
    public decimal LimiteAutorizacaoAutomatica { get; set; } = 1_000_000m;

    /// <summary>Região climática onde esta versão se aplica ("R5"); vazio = todas as regiões (produto nacional).</summary>
    public string RegiaoCodigo { get; set; } = string.Empty;
    /// <summary>Distância máxima (km) a uma estação para usar a estação; acima disto usa a grelha de satélite. Valor de exemplo: 30.</summary>
    public decimal RaioMaximoEstacaoKm { get; set; } = 30m;

    /// <summary>Risco coberto. Produtos antigos: seca. A cotação por cultura só escolhe produtos de seca; os outros pedem-se pelo id.</summary>
    public RiscoCoberto Risco { get; set; } = RiscoCoberto.Seca;
    /// <summary>Campanha a que o produto se aplica ("2026/2027"); vazio = qualquer campanha.</summary>
    public string Campanha { get; set; } = string.Empty;

    public Guid RaizId => ProdutoRaizId ?? Id;
    public List<FaseCobertura> Fases { get; set; } = [];
}
