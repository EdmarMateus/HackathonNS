namespace CadeLabs.Application.Models;

public record ResultadoElegibilidade(bool Elegivel, IReadOnlyList<string> Motivos, DateOnly? PrazoAdesaoAte);
