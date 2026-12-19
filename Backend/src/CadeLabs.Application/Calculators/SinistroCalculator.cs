using System.Globalization;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>O que o serviço verificou fora do cálculo, para as condições de A.6.</summary>
/// <param name="ProblemaFonte">Porque a fonte principal não serve para pagar sem Operador; nulo se está consolidada e com qualidade.</param>
public record VerificacoesPagamento(bool ApolicePaga, bool ParcelaCoincide, string? ProblemaFonte, bool EventoNovo, bool ContaValidada)
{
    /// <summary>O que o GGPN diz do evento (A.5). Nulo nos eventos anteriores: não entra nas condições.</summary>
    public SinalGgpn? Sinal { get; init; }
}

/// <summary>Entradas do cálculo de um evento: tudo o que decide fica guardado (EntradasJson) para o recálculo dar o mesmo valor.</summary>
/// <param name="JaPagoSeca">Indemnizações de seca já aprovadas nesta campanha.</param>
/// <param name="JaPagoExcesso">O mesmo para o excesso de chuva.</param>
/// <param name="Niveis">Tabela de A.5 gravada na apólice (pode ter os limites de seca reduzidos).</param>
/// <param name="MargemErroMm">Só informa (limítrofe): não é condição de A.6.</param>
public record EntradasSinistro(
    decimal Capital,
    decimal JaPagoSeca,
    decimal JaPagoExcesso,
    decimal ChuvaMm,
    decimal NormalMm,
    IReadOnlyList<NivelIndice> Niveis,
    decimal? ConfirmacaoIndicePct,
    string? FonteConfirmacao,
    decimal DiferencaMaxPp,
    decimal MargemErroMm,
    decimal LimiteAutomaticoAoa,
    VerificacoesPagamento Verificacoes);

/// <summary>Uma condição da aprovação automática (A.6).</summary>
public record CondicaoPagamento(string Codigo, string Descricao, bool Cumprida, string Detalhe);

public record ResultadoSinistro(TipoEventoIndice? Tipo, int? Nivel, string? NivelNome, decimal IndicePct, decimal ValorBruto, decimal JaPago, decimal Valor,
    EstadoEventoSinistro Estado, EstadoConsensoJanela Consenso, bool Limitrofe, IReadOnlyList<CondicaoPagamento> Condicoes, IReadOnlyList<string> Motivos,
    IReadOnlyList<string> Passos);

/// <summary>
/// Indemnização e aprovação de um evento (Anexo A.6). Função pura, sem relógio nem base de dados.
/// Valor = capital × taxa do nível − já pago nesta campanha pelo mesmo tipo de evento; o total da apólice nunca passa o capital.
/// Aprovado automaticamente só com todas as condições cumpridas; senão fica em revisão, com os motivos.
/// </summary>
public static class SinistroCalculator
{
    public const string EntradasAntigas = "EVENTO_ANTERIOR_AO_ANEXO_A";
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

    public static class Codigos
    {
        public const string Apolice = "APOLICE_ACTIVA_E_PAGA";
        public const string Parcela = "PARCELA_COINCIDE_COM_REFERENCIA";
        public const string FontePrincipal = "FONTE_PRINCIPAL_CONSOLIDADA";
        public const string Confirmacao = "FONTE_DE_CONFIRMACAO";
        public const string Sinal = "SINAL_GGPN";
        public const string EventoNovo = "EVENTO_NOVO";
        public const string Montante = "MONTANTE_ABAIXO_DO_LIMITE";
        public const string Conta = "CONTA_DE_PAGAMENTO_VALIDADA";
    }

    public static ResultadoSinistro Avaliar(EntradasSinistro e)
    {
        if (e.Niveis is not { Count: > 0 } || e.Niveis.Any(n => !Enum.IsDefined(n.Tipo)) || e.Verificacoes is null)
            throw new ValidacaoException(EntradasAntigas, "niveis", "Este evento foi calculado com regras anteriores: o valor guardado mantém-se, mas não se recalcula.");
        var tabela = new TabelaIndice(e.Niveis).Validar();
        var indice = TabelaIndice.Indice(e.ChuvaMm, e.NormalMm);
        var nivel = tabela.Avaliar(indice);
        var passos = new List<string> { T($"Índice = {e.ChuvaMm:0.0} mm ÷ {e.NormalMm:0.0} mm (normal) × 100 = {indice:0.0} %.") };

        decimal bruto = 0m, pago = 0m, valor = 0m;
        if (nivel is null) passos.Add("Nenhum nível atingido: sem indemnização.");
        else
        {
            bruto = nivel.IndemnizacaoPct / 100m * e.Capital;
            pago = nivel.Tipo == TipoEventoIndice.Seca ? e.JaPagoSeca : e.JaPagoExcesso;
            var restante = Math.Max(0m, e.Capital - e.JaPagoSeca - e.JaPagoExcesso);
            valor = Arredondamento.Aoa(Math.Clamp(bruto - pago, 0m, restante));
            passos.Add(T($"{nivel.Nome} ({(nivel.Tipo == TipoEventoIndice.Seca ? "abaixo" : "acima")} de {nivel.LimitePct:0.##} %): {e.Capital:N2} Kz × {nivel.IndemnizacaoPct:0.##} % = {bruto:N2} Kz."));
            passos.Add(T($"Menos {pago:N2} Kz já pagos nesta campanha por {(nivel.Tipo == TipoEventoIndice.Seca ? "seca" : "excesso")}: {valor:N2} Kz (o total da apólice nunca passa o capital)."));
        }

        // Fontes: o mesmo nível, ou uma diferença menor do que o limite.
        var nivelConf = e.ConfirmacaoIndicePct is { } c ? tabela.Avaliar(c) : null;
        var dif = e.ConfirmacaoIndicePct is { } ci ? Math.Abs(ci - indice) : (decimal?)null;
        var concorda = dif is not null && (nivelConf == nivel || dif < e.DiferencaMaxPp);
        var consenso = dif is null ? EstadoConsensoJanela.Preliminar : concorda ? EstadoConsensoJanela.Concordante : EstadoConsensoJanela.Divergente;
        var v = e.Verificacoes;
        var condicoes = new List<CondicaoPagamento>
        {
            new(Codigos.Apolice, "Apólice activa e prémio pago", v.ApolicePaga, v.ApolicePaga ? "Prémio pago e apólice em vigor." : "A apólice não está activa ou o prémio não está pago."),
            new(Codigos.Parcela, "Parcela coincide com a localização de referência", v.ParcelaCoincide,
                v.ParcelaCoincide ? "A parcela continua na zona da referência." : "A parcela já não coincide com a localização de referência da apólice."),
            new(Codigos.FontePrincipal, "Fonte principal consolidada e com qualidade", v.ProblemaFonte is null, v.ProblemaFonte ?? "Dados consolidados e dentro dos limites de qualidade."),
            new(Codigos.Confirmacao, "Comparação com o CHIRPS (diferença entre fontes)", concorda, dif is null
                ? "Não há segunda fonte de chuva para comparar neste período."
                : T($"{e.FonteConfirmacao}: {e.ConfirmacaoIndicePct:0.0} % ({nivelConf?.Nome ?? "sem evento"}), a {dif:0.0} pontos da fonte principal{(concorda ? "." : T($" (máximo {e.DiferencaMaxPp:0.##}, com outro nível)."))}")),
            new(Codigos.EventoNovo, "Evento ainda não registado", v.EventoNovo, v.EventoNovo ? "Primeiro registo deste nível na campanha." : "Este nível já está registado na campanha."),
            new(Codigos.Montante, "Montante abaixo do limite de aprovação automática", valor < e.LimiteAutomaticoAoa,
                T($"{valor:N2} Kz; o limite é {e.LimiteAutomaticoAoa:N2} Kz.")),
            new(Codigos.Conta, "Conta de pagamento validada", v.ContaValidada, v.ContaValidada ? "IBAN ou pagamento móvel validado." : "O cliente ainda não tem uma conta de pagamento validada.")
        };

        // Só um "não concorda" pede o Operador; sem dados do GGPN nada se contradiz.
        if (v.Sinal is { } s)
            condicoes.Insert(4, new(Codigos.Sinal, "Sinal GGPN (confirmação do evento)", s.Estado != EstadoSinalGgpn.NaoConcorda, $"{s.EstadoNome}. {s.Texto}"));

        EstadoEventoSinistro estado;
        List<string> motivos;
        if (nivel is null)
        {
            // Sem evento não há pagamento: só precisa do Operador se os dados não chegam para o afirmar ou se a outra fonte diz que houve evento.
            motivos = [.. new[] { v.ProblemaFonte, consenso == EstadoConsensoJanela.Divergente ? condicoes.First(x => x.Codigo == Codigos.Confirmacao).Detalhe : null,
                condicoes.FirstOrDefault(x => x.Codigo == Codigos.Sinal && !x.Cumprida)?.Detalhe }.OfType<string>()];
            estado = motivos.Count > 0 ? EstadoEventoSinistro.EmRevisao : EstadoEventoSinistro.Rejeitado;
            if (motivos.Count == 0) motivos.Add("A chuva ficou dentro do normal: nenhum limite foi passado.");
        }
        else
        {
            motivos = condicoes.Where(x => !x.Cumprida).Select(x => x.Detalhe).ToList();
            if (valor <= 0m) motivos.Add("Não há valor a pagar: o capital ou o nível já foram pagos nesta campanha.");
            estado = motivos.Count > 0 ? EstadoEventoSinistro.EmRevisao : EstadoEventoSinistro.Aprovado;
            if (motivos.Count == 0) motivos.Add("Todas as condições cumpridas: aprovado automaticamente.");
        }
        var limitrofe = tabela.Niveis.Any(n => Math.Abs(e.ChuvaMm - n.LimiteMm(e.NormalMm)) <= e.MargemErroMm);
        return new(nivel?.Tipo, nivel?.Grau, nivel?.Nome, Arredondamento.Mm(indice), Arredondamento.Aoa(bruto), Arredondamento.Aoa(pago), valor, estado, consenso, limitrofe,
            condicoes, motivos, passos);
    }

    private static string T(FormattableString s) => s.ToString(Pt);
}
