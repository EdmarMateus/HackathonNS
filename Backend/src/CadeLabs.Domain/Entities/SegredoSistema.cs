using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Segredo gerado pela própria aplicação e guardado na base de dados (ex.: chave de assinatura dos tokens quando
/// não vem da configuração). Nunca exposto pela API nem escrito nos logs.
/// </summary>
public class SegredoSistema : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
}
