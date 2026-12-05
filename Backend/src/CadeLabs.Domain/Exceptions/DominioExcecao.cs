namespace CadeLabs.Domain.Exceptions;

public class DomainException(string mensagem) : Exception(mensagem);
public class NotFoundException(string mensagem) : DomainException(mensagem);