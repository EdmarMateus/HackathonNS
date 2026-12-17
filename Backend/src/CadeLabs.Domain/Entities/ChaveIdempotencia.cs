using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Resultado guardado de um pedido com Idempotency-Key (A6, B5): a mesma chave com o mesmo corpo devolve este resultado; com outro corpo
/// dá 409. O âmbito junta o actor, o método e a rota, para a chave de um utilizador nunca servir outro. Guardada 7 dias.
/// </summary>
public class ChaveIdempotencia : BaseEntity
{
    public string Ambito { get; set; } = string.Empty;
    public string Chave { get; set; } = string.Empty;
    public string HashCorpo { get; set; } = string.Empty;
    public bool Concluida { get; set; }
    public int StatusCode { get; set; }
    public string? CorpoResposta { get; set; }
    public string? TipoConteudo { get; set; }
    public string? ActorSub { get; set; }
    public DateTime ExpiraEm { get; set; }
}
