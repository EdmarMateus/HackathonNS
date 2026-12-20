using CadeLabs.Application.Demo;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record DemoParcelaResponse(Guid Id, string Nome, string Agricultor, string Fazenda, Provincia Provincia, Cultura Cultura, decimal AreaHectares);

/// <summary>Chuva injectada (fonte DEMO): total, % da normal e dias que faltam no período.</summary>
public record DemoChuvaResponse(string Fonte, string Cenario, decimal TotalMm, decimal PctNormal, int Dias, int DiasEmFalta);

public record DemoNotificacaoResponse(string Titulo, string Mensagem);

/// <param name="AvaliadaEm">Para onde se avança o relógio: o fim do período mais os dias de consolidação.</param>
/// <param name="Decisao">"Automática" ou "Operador"; nula sem evento. <paramref name="Porque"/> diz os motivos.</param>
public record DemoApoliceResponse(Guid Id, string Numero, Guid ParcelaId, string Parcela, string Agricultor, Cultura Cultura, string Campanha, DateOnly Inicio, DateOnly Fim,
    decimal NormalMm, string Estacao, decimal Capital, decimal Premio, DateOnly AvaliadaEm, DemoChuvaResponse? Chuva, EventoSinistroResponse? Evento, string? Decisao,
    IReadOnlyList<string> Porque, DemoNotificacaoResponse? Notificacao)
{
    /// <summary>O último pedido repetia um evento já registado: foi rejeitado.</summary>
    public bool Duplicado { get; init; }
    public string Mensagem { get; init; } = "";
    /// <summary>Apólice real (emitida pelo fluxo normal) levada à demonstração.</summary>
    public bool Real { get; init; }
    /// <summary>Todos os eventos, do primeiro ao último: num excesso que sobe de nível há dois.</summary>
    public IReadOnlyList<EventoSinistroResponse> Eventos { get; init; } = [];
    /// <summary>Há uma indemnização aprovada e ainda não recebida.</summary>
    public bool PorPagar { get; init; }
}

public record DemoApoliceRealResponse(Guid Id, string Numero, string Parcela, string Agricultor, Cultura? Cultura);

public record DemoPropostaResponse(Guid Id, string? Referencia, string Parcela, string Agricultor, Cultura Cultura, string EstadoNome, decimal Premio);

public record DemoPassoResponse(string Titulo, string Detalhe);

/// <summary>"Percorrer tudo": cada passo, do agricultor à notificação, e a apólice no fim.</summary>
public record DemoPercursoResponse(IReadOnlyList<DemoPassoResponse> Passos, DemoApoliceResponse Apolice);

public record DemoCenarioResponse(CenarioChuva Codigo, string Nome, decimal Pct);

public record DemoSessaoResponse(IReadOnlyList<DemoParcelaResponse> Parcelas, IReadOnlyList<DemoCenarioResponse> Cenarios, IReadOnlyList<DemoApoliceResponse> Apolices,
    IReadOnlyList<DemoApoliceRealResponse> Reais, IReadOnlyList<DemoPropostaResponse> Propostas);

public record DemoReporResponse(int ApolicesRemovidas);
