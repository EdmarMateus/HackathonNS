using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

public interface IElegibilidadeService
{
    ResultadoElegibilidade Avaliar(ContextoElegibilidade contexto);
}
