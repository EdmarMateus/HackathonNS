namespace CadeLabs.Domain.Exceptions;

public sealed class ViolacaoDeInvarianteException(string message) : Exception(message);
