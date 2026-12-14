using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Fonte de dados de chuva (estações INAMET, CHIRPS, ERA5-Land...). Trocar de fonte é mudar dados
/// (papel, estado, atribuições), nunca código: nenhum service conhece o nome de uma fonte.
/// </summary>
public class FonteDados : BaseEntity
{
    /// <summary>Identificador estável usado nos ficheiros (coluna "fonte"), ex.: "CHIRPS". Único.</summary>
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public TipoFonteDados Tipo { get; set; }
    /// <summary>Papel declarado. O papel em cada região está em <see cref="AtribuicaoFonte"/>.</summary>
    public PapelFonte Papel { get; set; }
    public EstadoFonte Estado { get; set; } = EstadoFonte.Quarentena;
    /// <summary>Inactiva: os dados guardam-se, mas a fonte não entra na escolha de quem decide.</summary>
    public bool Activa { get; set; }
    /// <summary>Período dos valores tal como são ingeridos.</summary>
    public Granularidade ResolucaoTemporal { get; set; } = Granularidade.Diaria;
    public string? Licenca { get; set; }
    public string? CustoNota { get; set; }
    /// <summary>Porque está neste papel e estado (texto mostrado ao júri e à auditoria).</summary>
    public string? Justificacao { get; set; }
    /// <summary>
    /// Chave do adaptador que lê esta fonte (ex.: "ImportadorFicheiro", "FonteSimulada"), resolvida pelo IAdapterFactory.
    /// Fonte nova = chave existente + configuração, sem código novo.
    /// </summary>
    public string TipoAdapter { get; set; } = string.Empty;
    /// <summary>Parâmetros do adaptador em JSON (ex.: cenários da fonte simulada). Nunca segredos.</summary>
    public string? ConfigJson { get; set; }
}
