namespace CadeLabs.Domain.Exceptions;

public class DomainException(string mensagem) : Exception(mensagem);
public class NotFoundException(string mensagem) : DomainException(mensagem);
/// <summary>O perfil de quem pediu não pode fazer esta acção (403).</summary>
public class AccaoNaoPermitidaException(string mensagem) : DomainException(mensagem);