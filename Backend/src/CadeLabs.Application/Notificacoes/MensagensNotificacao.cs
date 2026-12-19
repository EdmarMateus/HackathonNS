using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Notificacoes;

/// <summary>Textos curtos, em português simples, para o agricultor.</summary>
public static class MensagensNotificacao
{
    public const string TituloApoliceActiva = "Apólice activa";

    public static string ApoliceActiva(Apolice apolice, CondicoesApolice c) =>
        $"A apólice {apolice.Numero} está activa. Pagou {apolice.PremioTotal.ToValor()} AOA. Cobre de {c.PeriodoInicio.ToData()} a {c.PeriodoFim.ToData()}. " +
        $"Medimos a chuva: {c.Referencia.Nome}. Recebe dinheiro se chover menos de {Limite(c, TipoEventoIndice.Seca)} ou mais de {Limite(c, TipoEventoIndice.Excesso)} " +
        "no período (1 mm = 1 litro por metro quadrado).";

    private static string Limite(CondicoesApolice c, TipoEventoIndice tipo) => c.Limites.Where(l => l.Tipo == tipo).MinBy(l => l.Grau)!.LimiteMm.ToMm();

    public static string Chuva(EstacaoMeteorologica estacao, decimal milimetros, AcompanhamentoResponse a) =>
        $"Choveu {milimetros.ToMm()} na {LocalFonte(estacao.Nome)} ({milimetros.ToLitros()} litros por metro quadrado). {a.Mensagem}";

    /// <summary>"estação INAMET Lubango", ou o próprio nome se já for uma célula de satélite.</summary>
    private static string LocalFonte(string nome) => nome.StartsWith("célula", StringComparison.OrdinalIgnoreCase) || nome.StartsWith("estação", StringComparison.OrdinalIgnoreCase)
        ? nome : $"estação {nome}";

    public static string AlertaGgpen(string provincia, string descricao, EstacaoMeteorologica? estacao) =>
        $"Alerta de seca do GGPEN na sua província ({provincia}): {descricao} " +
        $"O pagamento só depende da chuva na referência da sua apólice{(estacao is null ? "" : $" ({LocalFonte(estacao.Nome)})")}, " +
        "em mm (1 mm = 1 litro por metro quadrado).";
}
