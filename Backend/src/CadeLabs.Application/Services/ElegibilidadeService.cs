using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Services;

/// <summary>Regras de aceitação. Devolve todos os motivos de recusa, em linguagem simples.</summary>
public class ElegibilidadeService(IClock clock) : IElegibilidadeService
{
    public ResultadoElegibilidade Avaliar(ContextoElegibilidade c)
    {
        var motivos = new List<string>();
        var dataAdesao = c.DataAdesao ?? clock.Hoje;
        DateOnly? prazoAte = null;

        // (1) produto activo para a cultura
        if (c.Produto is null || !c.Produto.Activo)
            motivos.Add($"Ainda não temos seguro para a cultura {c.Cultura.GetDescription()}.");

        // (2) estação meteorológica na província
        if (c.Estacao is null)
            motivos.Add($"Não há estação meteorológica na província {c.Provincia.GetDescription()} para medir a chuva da sua lavra.");

        // (3) adesão dentro do prazo após a sementeira
        if (c.Produto is not null)
        {
            prazoAte = c.DataSementeira.AddDays(c.Produto.PrazoAdesaoDiasAposSementeira);
            if (dataAdesao > prazoAte)
                motivos.Add(
                    $"O prazo para aderir terminou. Semeou a {c.DataSementeira.ToData()} e só podia aderir até " +
                    $"{prazoAte.Value.ToData()} ({c.Produto.PrazoAdesaoDiasAposSementeira} dias depois da sementeira).");
        }

        // (4) capital positivo
        if (c.Capital is <= 0)
            motivos.Add("O valor seguro (capital) tem de ser maior que zero.");

        return new ResultadoElegibilidade(motivos.Count == 0, motivos, prazoAte);
    }
}
