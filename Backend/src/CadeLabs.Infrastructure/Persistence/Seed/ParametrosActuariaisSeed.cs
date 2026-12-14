using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Parâmetros actuariais iniciais. Idempotente: só insere os códigos que faltam e nunca altera um valor já gravado
/// (uma alteração faz-se por PUT /api/v1/parametros/{codigo}, com motivo e auditoria).
/// </summary>
public static class ParametrosActuariaisSeed
{
    private const string Origem = "Proposta CADE Labs (P1d), sem calibração";
    private const string Pendente =
        " Valor de partida escolhido para o hackathon, não medido: a NOSSA confirma ou corrige antes de uso real (estado Provisório).";

    public static IReadOnlyList<ParametroActuarial> Iniciais =>
    [
        Gate(CodigosParametros.GateViesMaxMm, "Viés médio máximo, em valor absoluto, de uma fonte face à referência, para sair de sombra.",
            3.0m, "mm/pêntada", "Cerca de 10% de uma pêntada húmida típica de 30 mm."),
        Gate(CodigosParametros.GateEamMaxMm, "Erro absoluto médio máximo de uma fonte face à referência, para sair de sombra.",
            10.0m, "mm/pêntada", "Da ordem do erro publicado de produtos de satélite contra estações em pêntadas; a medir em Angola."),
        Gate(CodigosParametros.GateCorrelacaoMin, "Correlação de Pearson mínima entre a fonte e a referência, por pêntada.",
            0.70m, "adimensional", "Concordância forte na variação de pêntada para pêntada."),
        Gate(CodigosParametros.GateCompletudeMinPct, "Completude mínima: percentagem de pares local × pêntada com as duas fontes.",
            80m, "%", "Com menos de 80% de pares, as estatísticas dependem demasiado de quais pêntadas faltam."),
        Gate(CodigosParametros.GatePentadasMin, "Número mínimo de pares local × pêntada comparados (N).",
            36m, "pêntadas", "Uma estação chuvosa (cerca de 6 meses) num local.")
    ];

    private static ParametroActuarial Gate(string codigo, string descricao, decimal valor, string unidade, string razao) => new()
    {
        Codigo = codigo,
        Descricao = descricao,
        Valor = valor,
        Unidade = unidade,
        Escopo = EscopoParametro.Global,
        Estado = EstadoParametro.Provisorio,
        Origem = Origem,
        Justificacao = razao + Pendente,
        Versao = 1,
        ValidoDe = new DateOnly(2026, 1, 1)
    };

    public static async Task SeedAsync(AppDbContext context, CancellationToken ct)
    {
        var existentes = await context.ParametrosActuariais.Select(p => p.Codigo).ToListAsync(ct);
        foreach (var p in Iniciais.Where(p => !existentes.Contains(p.Codigo)))
            context.ParametrosActuariais.Add(p);
        await context.SaveChangesAsync(ct);
    }
}
