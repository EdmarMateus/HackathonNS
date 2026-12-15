using CadeLabs.Application.Configuracao;

namespace CadeLabs.Application.Seguranca;

/// <summary>Bloqueio temporário crescente: a cada N falhas seguidas (5), bloqueia 1, depois 5, depois 15 minutos.</summary>
public static class RegraBloqueio
{
    /// <summary>Duração do bloqueio depois desta falha (falhasSeguidas já inclui a falha actual); null = sem bloqueio.</summary>
    public static TimeSpan? Duracao(int falhasSeguidas, OpcoesProteccaoEntrada opcoes)
    {
        var porBloqueio = Math.Max(1, opcoes.FalhasPorBloqueio);
        if (falhasSeguidas <= 0 || falhasSeguidas % porBloqueio != 0 || opcoes.MinutosBloqueio.Length == 0)
            return null;
        var ordem = falhasSeguidas / porBloqueio - 1;
        return TimeSpan.FromMinutes(opcoes.MinutosBloqueio[Math.Min(ordem, opcoes.MinutosBloqueio.Length - 1)]);
    }
}
