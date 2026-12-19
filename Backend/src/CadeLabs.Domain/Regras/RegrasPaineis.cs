using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Regras;

/// <summary>Regras simples e documentadas dos painéis e da fila de trabalho (A3, A5, A9, B2). Funções puras.</summary>
public static class RegrasPaineis
{
    /// <summary>Dias de prazo de resposta ao agricultor por prioridade do caso: Alta 2, Normal 5, Baixa 10.</summary>
    public static int DiasPrazoCaso(PrioridadeCaso p) => p switch { PrioridadeCaso.Alta => 2, PrioridadeCaso.Baixa => 10, _ => 5 };

    /// <summary>Prazo de autorização de um pagamento e de revisão de um relatório: 2 dias depois de criado ou enviado.</summary>
    public const int DiasPrazoPagamento = 2;
    public const int DiasPrazoRelatorio = 2;

    /// <summary>
    /// Prioridade de um item da fila: Alta se o prazo é hoje ou já passou, ou se o recurso já é urgente (caso Alta, pagamento em excepção,
    /// fonte atrasada); Média se o prazo é amanhã ou depois de amanhã; senão Normal.
    /// </summary>
    public static PrioridadeFila PrioridadeFila(DateOnly? prazo, DateOnly hoje, bool urgente)
    {
        if (urgente) return Enums.PrioridadeFila.Alta;
        if (prazo is not { } p) return Enums.PrioridadeFila.Normal;
        if (p <= hoje) return Enums.PrioridadeFila.Alta;
        return p <= hoje.AddDays(2) ? Enums.PrioridadeFila.Media : Enums.PrioridadeFila.Normal;
    }

    /// <summary>Dias de cobertura por omissão quando o produto não tem fases (vigência = sementeira + 180 dias).</summary>
    public const int DiasVigenciaSemFases = 180;

    /// <summary>
    /// Estado de cobertura (A5): Activa só com o prémio confirmado e a vigência iniciada (e não terminada nem encerrada);
    /// sem prémio confirmado AguardaPremio; antes do início AguardaInicio; depois do fim, encerrada ou recusada, Expirada.
    /// </summary>
    public static EstadoCoberturaApolice EstadoCobertura(EstadoApolice estado, DateOnly inicio, DateOnly fim, DateOnly hoje)
    {
        if (estado is EstadoApolice.Encerrada or EstadoApolice.Recusada or EstadoApolice.Arquivada) return EstadoCoberturaApolice.Expirada;
        if (estado is EstadoApolice.Cotada or EstadoApolice.AguardaPagamento) return EstadoCoberturaApolice.AguardaPremio;
        if (hoje < inicio) return EstadoCoberturaApolice.AguardaInicio;
        return hoje > fim ? EstadoCoberturaApolice.Expirada : EstadoCoberturaApolice.Activa;
    }

    /// <summary>Distância em metros entre dois pontos (fórmula de Haversine, raio médio da Terra 6 371 km).</summary>
    public static double DistanciaMetros(double lat1, double lon1, double lat2, double lon2)
    {
        const double raio = 6_371_000d;
        double r(double g) => g * Math.PI / 180d;
        var dLat = r(lat2 - lat1);
        var dLon = r(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(r(lat1)) * Math.Cos(r(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * raio * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}
