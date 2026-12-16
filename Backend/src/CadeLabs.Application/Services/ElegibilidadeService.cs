using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Regras;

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

        // (2) fonte de chuva: estação dentro do raio ou célula da grelha de satélite (já não basta "a província ter estação")
        if (c.Estacao is null && c.Fonte is null)
            motivos.Add($"Não conseguimos medir a chuva da sua lavra ({c.Provincia.GetDescription()}): não há estação meteorológica " +
                        $"a menos de {(c.Produto?.RaioMaximoEstacaoKm ?? 30m):0.##} km nem dados de satélite para este local. " +
                        "Confirme as coordenadas da lavra.");

        // (3) adesão dentro do prazo após a sementeira
        if (c.Produto is not null)
        {
            prazoAte = c.DataSementeira.AddDays(c.Produto.PrazoAdesaoDiasAposSementeira);
            if (dataAdesao > prazoAte)
                motivos.Add(
                    $"O prazo para aderir terminou. Semeou a {c.DataSementeira.ToData()} e só podia aderir até " +
                    $"{prazoAte.Value.ToData()} ({c.Produto.PrazoAdesaoDiasAposSementeira} dias depois da sementeira).");
        }

        // (5) sementeira dentro da época chuvosa da região da fonte de chuva (± tolerância)
        if (c.Regiao is { } r && !r.DentroDaEpoca(c.DataSementeira, c.ToleranciaEpocaDias))
        {
            var (inicio, fim) = r.EpocaMaisProxima(c.DataSementeira);
            motivos.Add(
                $"A sementeira a {c.DataSementeira.ToData()} está fora da época chuvosa da região {r.Nome} ({r.Codigo}), " +
                $"que vai de {inicio.ToData()} a {fim.ToData()} (aceitamos até {c.ToleranciaEpocaDias} dias antes ou depois). " +
                "Fora da época, a falta de chuva é normal e não é um risco que o seguro cubra.");
        }

        // (6) produto de uma campanha ou de uma região: a sementeira e a fonte de chuva têm de coincidir
        if (c.Produto is { Campanha.Length: > 0 } pc && Campanha.De(c.DataSementeira) != pc.Campanha)
            motivos.Add($"O produto {pc.Nome} é da campanha {pc.Campanha}; a sementeira a {c.DataSementeira.ToData()} é da campanha {Campanha.De(c.DataSementeira)}.");
        if (c.Produto is { RegiaoCodigo.Length: > 0 } pr && c.Fonte is { } f && f.RegiaoCodigo != pr.RegiaoCodigo)
            motivos.Add($"O produto {pr.Nome} só se aplica à região {pr.RegiaoCodigo}; a fonte de chuva da lavra é da região {f.RegiaoCodigo}.");

        // (4) capital positivo
        if (c.Capital is <= 0)
            motivos.Add("O valor seguro (capital) tem de ser maior que zero.");

        return new ResultadoElegibilidade(motivos.Count == 0, motivos, prazoAte);
    }
}
