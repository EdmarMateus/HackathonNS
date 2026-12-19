using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Indemnização paramétrica (funções puras).
///   P          = soma da chuva da estação entre Sementeira+DiaInicio e Sementeira+DiaFim
///   Severidade = clamp((Gatilho − P) / (Gatilho − Saída), 0, 1)
///   ValorFase  = Capital × PesoCapital × Severidade (2 casas)
///   Total      = Σ ValorFase das fases fechadas, limitado ao Capital
/// Qualidade de dados: a janela "terminou" quando há leitura no último dia (ou passaram
/// <see cref="ToleranciaDiasDados"/> dias do fim). Terminada com pelo menos o mínimo de dados da versão do produto
/// (por omissão 80%) → Fechada (dias sem leitura contam 0 mm); abaixo do mínimo → SuspensaDadosInsuficientes, sem valor.
/// </summary>
public static class IndemnizacaoCalculator
{
    public const decimal CoberturaMinima = 0.80m;
    public const int ToleranciaDiasDados = 10;

    public static ResultadoIndemnizacao Calcular(
        IEnumerable<FaseCobertura> fases,
        decimal capital,
        DateOnly dataSementeira,
        IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras,
        DateOnly hoje,
        string nomeEstacao,
        decimal coberturaMinima = CoberturaMinima)
    {
        var resultados = fases.OrderBy(f => f.DiaInicio)
            .Select(f => AvaliarFase(f, capital, dataSementeira, leituras, hoje, nomeEstacao, coberturaMinima))
            .ToList();
        return Consolidar(resultados, capital);
    }

    /// <summary>Junta fases já avaliadas (calculadas agora ou lidas da BD) numa decisão.</summary>
    public static ResultadoIndemnizacao Consolidar(IReadOnlyList<ResultadoFase> fases, decimal capital)
    {
        var decidida = fases.Count > 0 && fases.All(f => f.Estado == EstadoAvaliacaoFase.Fechada);
        var soma = fases.Sum(f => f.ValorCalculado ?? 0m);
        var total = Math.Min(soma, capital);

        var passos = fases.Select(f => f.PassoResumo).ToList();
        passos.Add(decidida
            ? $"Total: {string.Join(" + ", fases.Select(f => (f.ValorCalculado ?? 0m).ToValor()))} = {soma.ToValor()} AOA" +
              (soma > capital ? $", limitado ao capital de {capital.ToValor()} AOA → {total.ToValor()} AOA" : "")
            : $"Ainda sem decisão: {fases.Count(f => f.Estado == EstadoAvaliacaoFase.Fechada)} de {fases.Count} fases fechadas.");

        return new ResultadoIndemnizacao(fases, decidida, total, passos);
    }

    public static ResultadoFase AvaliarFase(
        FaseCobertura fase,
        decimal capital,
        DateOnly dataSementeira,
        IEnumerable<(DateOnly Data, decimal Milimetros)> leituras,
        DateOnly hoje,
        string nomeEstacao,
        decimal coberturaMinima = CoberturaMinima) => fase.Indice switch
    {
        TipoIndice.Cdd => AvaliarFaseCdd(fase, capital, dataSementeira, leituras.ToList(), hoje, nomeEstacao, coberturaMinima),
        TipoIndice.Spi => AvaliarFaseIndisponivel(fase, capital, dataSementeira, leituras.ToList(), nomeEstacao),
        TipoIndice.ExcessoMm => AvaliarFaseExcesso(fase, capital, dataSementeira, leituras, hoje, nomeEstacao, coberturaMinima),
        _ => AvaliarFaseAcumulada(fase, capital, dataSementeira, leituras, hoje, nomeEstacao, coberturaMinima)
    };

    /// <summary>"estação INAMET Lubango" ou "grelha de satélite CHIRPS (célula …)".</summary>
    public static string LocalFonte(string nomeFonte) =>
        nomeFonte.StartsWith("Grelha", StringComparison.OrdinalIgnoreCase) ? "g" + nomeFonte[1..] : $"estação {nomeFonte}";

    private static string PassoIndice(IIndicador i, decimal gatilho, decimal saida) =>
        $"Índice usado: {i.Nome} ({i.Unidade}), porque {i.Porque} " +
        (i.MaiorEPior
            ? $"Começa a pagar acima de {gatilho:0.##} {i.Unidade}; paga o máximo com {saida:0.##} {i.Unidade} ou mais."
            : $"Começa a pagar abaixo de {gatilho:0.##} {i.Unidade}; paga o máximo com {saida:0.##} {i.Unidade} ou menos.");

    /// <summary>Janela, dias com dados e estado (comum a todos os índices). Dado em falta nunca é zero: abaixo do mínimo suspende.</summary>
    private static (DateOnly Inicio, DateOnly Fim, int DiasJanela, int DiasComDados, EstadoAvaliacaoFase Estado, decimal Acumulado)
        Janela(FaseCobertura fase, DateOnly dataSementeira, IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly hoje, decimal coberturaMinima)
    {
        var inicio = dataSementeira.AddDays(fase.DiaInicio);
        var fim = dataSementeira.AddDays(fase.DiaFim);
        var diasJanela = fase.DiaFim - fase.DiaInicio + 1;
        var naJanela = leituras.Where(l => l.Data >= inicio && l.Data <= fim).ToList();
        var diasComDados = naJanela.Select(l => l.Data).Distinct().Count();
        var terminou = naJanela.Any(l => l.Data == fim) || hoje > fim.AddDays(ToleranciaDiasDados);
        var cobertura = (decimal)diasComDados / diasJanela;
        var estado = diasComDados >= diasJanela || (terminou && cobertura >= coberturaMinima)
            ? EstadoAvaliacaoFase.Fechada
            : terminou ? EstadoAvaliacaoFase.SuspensaDadosInsuficientes : EstadoAvaliacaoFase.EmObservacao;
        return (inicio, fim, diasJanela, diasComDados, estado, naJanela.Sum(l => l.Milimetros));
    }

    /// <summary>CDD: gatilho e saída em dias; paga quando a sequência seca passa o gatilho.</summary>
    private static ResultadoFase AvaliarFaseCdd(FaseCobertura fase, decimal capital, DateOnly dataSementeira,
        IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly hoje, string nomeEstacao, decimal coberturaMinima)
    {
        var ind = CatalogoIndicadores.Cdd;
        var (inicio, fim, diasJanela, diasComDados, estado, p) = Janela(fase, dataSementeira, leituras, hoje, coberturaMinima);
        var cdd = ind.Calcular(leituras, inicio, fim).Valor;
        var (g, s) = (fase.GatilhoMm, fase.SaidaMm);
        var severidade = ind.Severidade(cdd, g, s);
        var maximo = Arredondar(capital * fase.PesoCapital);
        var valor = Arredondar(capital * fase.PesoCapital * severidade);
        var fechada = estado == EstadoAvaliacaoFase.Fechada;
        var suspensa = estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes;
        var local = LocalFonte(nomeEstacao);
        string D(decimal d) => $"{d:0.##} dia{(d == 1 ? "" : "s")}";

        var passos = new List<string>
        {
            $"Janela: {inicio.ToData()} a {fim.ToData()} ({diasJanela} dias). Dias com dados: {diasComDados} de {diasJanela}" +
                (fechada && diasComDados < diasJanela ? $" (≥ {coberturaMinima.ToPercentagem()}: um dia sem leitura quebra a sequência seca)." : "."),
            $"Maior sequência de dias seguidos com menos de {IndicadorCdd.LimiarDiaSecoMm:0} mm na {local}: {D(cdd)} (chuva total {p.ToMm()}).",
            $"Gatilho {D(g)} (acima disto começa a pagar); saída {D(s)} (igual ou acima disto paga o máximo).",
            cdd <= g ? $"{cdd:0} ≤ {g:0.##} → severidade 0%"
                : cdd >= s ? $"{cdd:0} ≥ {s:0.##} → severidade 100%"
                : $"Severidade = ({cdd:0} − {g:0.##}) ÷ ({s:0.##} − {g:0.##}) = {severidade.ToPercentagem()}",
            suspensa
                ? $"Menos de {coberturaMinima.ToPercentagem()} dos dias com dados → decisão suspensa, sem valor."
                : $"Valor = capital {capital.ToValor()} × peso {fase.PesoCapital.ToPercentagem()} × severidade {severidade.ToPercentagem()} = {valor.ToValor()} AOA" +
                  (fechada ? "" : " (provisório: a fase ainda não fechou)"),
            PassoIndice(ind, g, s)
        };

        var explicacao = estado switch
        {
            EstadoAvaliacaoFase.Fechada when cdd <= g => $"A maior sequência seca foi de {D(cdd)}, dentro do limite de {D(g)}: sem perda indemnizável.",
            EstadoAvaliacaoFase.Fechada when cdd >= s => $"Houve {D(cdd)} seguidos sem chuva útil, igual ou acima de {D(s)}: seca grave. Recebe o máximo da fase: {maximo.ToValor()} AOA.",
            EstadoAvaliacaoFase.Fechada => $"Houve {D(cdd)} seguidos sem chuva útil, acima do gatilho de {D(g)}. Recebe {valor.ToValor()} AOA.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes => $"Decisão suspensa: só há dados de {diasComDados} de {diasJanela} dias da {local} (mínimo {coberturaMinima.ToPercentagem()}).",
            _ => $"Em observação: até agora a maior sequência seca é de {D(cdd)} em {diasComDados} de {diasJanela} dias. Paga se passar {D(g)}."
        };
        var simples = estado switch
        {
            EstadoAvaliacaoFase.Fechada when cdd <= g => $"Nesta fase nunca passaram mais de {D(g)} seguidos sem chuva (o máximo foi {D(cdd)}). Por isso esta fase não paga.",
            EstadoAvaliacaoFase.Fechada => $"Houve {D(cdd)} seguidos quase sem chuva (menos de 1 mm por dia). O limite era {D(g)}. Por isso recebe {valor.ToValor()} AOA desta fase.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes => $"Só recebemos a chuva de {diasComDados} dos {diasJanela} dias desta fase. Sem dados suficientes não podemos decidir: a decisão fica suspensa (não é zero).",
            _ => $"Até agora, o período mais longo sem chuva útil foi de {D(cdd)}. Esta fase paga se passar {D(g)} seguidos."
        };
        var resumo = suspensa
            ? $"{fase.Nome}: só {diasComDados} de {diasJanela} dias com dados (< {coberturaMinima.ToPercentagem()}) → decisão suspensa, sem valor"
            : $"{fase.Nome}: {D(cdd)} secos seguidos; gatilho {g:0.##}, saída {s:0.##} → severidade {severidade.ToFraccao()} → " +
              $"{capital.ToValor()} × {fase.PesoCapital.ToPercentagem()} × {severidade.ToFraccao()} = {valor.ToValor()} AOA" + (fechada ? "" : " (provisório)");

        return new ResultadoFase(inicio, fim, estado, p, diasComDados, diasJanela,
            suspensa ? null : Math.Round(severidade, 4, MidpointRounding.AwayFromZero), maximo, fechada ? valor : null,
            explicacao, simples, resumo, passos, TipoIndice.Cdd, cdd, ind.Unidade);
    }

    /// <summary>Índice sem dados para calcular (SPI): a fase fica em observação e nunca paga nem recusa por isso.</summary>
    private static ResultadoFase AvaliarFaseIndisponivel(FaseCobertura fase, decimal capital, DateOnly dataSementeira,
        IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, string nomeEstacao)
    {
        var ind = CatalogoIndicadores.Para(fase.Indice);
        var inicio = dataSementeira.AddDays(fase.DiaInicio);
        var fim = dataSementeira.AddDays(fase.DiaFim);
        var naJanela = leituras.Where(l => l.Data >= inicio && l.Data <= fim).ToList();
        var motivo = ind.Calcular(leituras, inicio, fim).Motivo ?? IndicadorSpi.MotivoIndisponivel;
        return new ResultadoFase(inicio, fim, EstadoAvaliacaoFase.EmObservacao, naJanela.Sum(l => l.Milimetros),
            naJanela.Select(l => l.Data).Distinct().Count(), fase.DiaFim - fase.DiaInicio + 1, null,
            Arredondar(capital * fase.PesoCapital), null, motivo, motivo, $"{fase.Nome}: {motivo}",
            [$"{motivo} ({LocalFonte(nomeEstacao)})", PassoIndice(ind, fase.GatilhoMm, fase.SaidaMm)], fase.Indice, null, ind.Unidade);
    }

    private static ResultadoFase AvaliarFaseAcumulada(
        FaseCobertura fase,
        decimal capital,
        DateOnly dataSementeira,
        IEnumerable<(DateOnly Data, decimal Milimetros)> leituras,
        DateOnly hoje,
        string nomeEstacao,
        decimal coberturaMinima)
    {
        var inicio = dataSementeira.AddDays(fase.DiaInicio);
        var fim = dataSementeira.AddDays(fase.DiaFim);
        var diasJanela = fase.DiaFim - fase.DiaInicio + 1;

        var naJanela = leituras.Where(l => l.Data >= inicio && l.Data <= fim).ToList();
        var p = naJanela.Sum(l => l.Milimetros);
        var diasComDados = naJanela.Select(l => l.Data).Distinct().Count();

        var terminou = naJanela.Any(l => l.Data == fim) || hoje > fim.AddDays(ToleranciaDiasDados);
        var cobertura = (decimal)diasComDados / diasJanela;
        var estado = diasComDados >= diasJanela || (terminou && cobertura >= coberturaMinima)
            ? EstadoAvaliacaoFase.Fechada
            : terminou
                ? EstadoAvaliacaoFase.SuspensaDadosInsuficientes
                : EstadoAvaliacaoFase.EmObservacao;

        var (g, s) = (fase.GatilhoMm, fase.SaidaMm);
        var severidade = Severidade(p, g, s);
        var maximo = Arredondar(capital * fase.PesoCapital);
        var valor = Arredondar(capital * fase.PesoCapital * severidade);
        var fechada = estado == EstadoAvaliacaoFase.Fechada;
        var suspensa = estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes;

        var passos = new List<string>
        {
            $"Janela: {inicio.ToData()} a {fim.ToData()} ({diasJanela} dias). Dias com dados: {diasComDados} de {diasJanela}" +
                (fechada && diasComDados < diasJanela ? $" (≥ {coberturaMinima.ToPercentagem()}: os dias sem leitura contam 0 mm)." : "."),
            $"Chuva acumulada na {LocalFonte(nomeEstacao)}: {p.ToMm()} = {p.ToLitros()} litros por metro quadrado.",
            $"Gatilho {g.ToMm()} (abaixo disto começa a pagar); saída {s.ToMm()} (igual ou abaixo disto paga o máximo).",
            p >= g
                ? $"{p.ToLitros()} ≥ {g.ToLitros()} → severidade 0%"
                : p <= s
                    ? $"{p.ToLitros()} ≤ {s.ToLitros()} → severidade 100%"
                    : $"Severidade = ({g.ToLitros()} − {p.ToLitros()}) ÷ ({g.ToLitros()} − {s.ToLitros()}) = " +
                      $"{(g - p).ToLitros()} ÷ {(g - s).ToLitros()} = {severidade.ToPercentagem()}",
            suspensa
                ? $"Menos de {coberturaMinima.ToPercentagem()} dos dias com dados → decisão suspensa, sem valor."
                : $"Valor = capital {capital.ToValor()} × peso {fase.PesoCapital.ToPercentagem()} × severidade {severidade.ToPercentagem()} = {valor.ToValor()} AOA" +
                  (fechada ? "" : " (provisório: a fase ainda não fechou)"),
            PassoIndice(CatalogoIndicadores.AcumuladaMm, g, s)
        };

        return new ResultadoFase(inicio, fim, estado, p, diasComDados, diasJanela,
            suspensa ? null : Math.Round(severidade, 4, MidpointRounding.AwayFromZero),
            maximo,
            fechada ? valor : null,
            Explicacao(estado, p, g, s, maximo, valor, diasComDados, diasJanela, nomeEstacao, coberturaMinima),
            MensagemSimples(estado, p, g, s, diasComDados, diasJanela, fechada ? valor : null),
            PassoResumo(fase, estado, p, capital, severidade, valor, diasComDados, diasJanela, coberturaMinima),
            passos, TipoIndice.AcumuladaMm, p, "mm");
    }

    private static ResultadoFase AvaliarFaseExcesso(
        FaseCobertura fase,
        decimal capital,
        DateOnly dataSementeira,
        IEnumerable<(DateOnly Data, decimal Milimetros)> leituras,
        DateOnly hoje,
        string nomeEstacao,
        decimal coberturaMinima)
    {
        var ind = CatalogoIndicadores.ExcessoMm;
        var lista = leituras.ToList();
        var (inicio, fim, diasJanela, diasComDados, estado, p) = Janela(fase, dataSementeira, lista, hoje, coberturaMinima);
        var (g, s) = (fase.GatilhoMm, fase.SaidaMm);
        var severidade = ind.Severidade(p, g, s);
        var maximo = Arredondar(capital * fase.PesoCapital);
        var valor = Arredondar(capital * fase.PesoCapital * severidade);
        var fechada = estado == EstadoAvaliacaoFase.Fechada;
        var suspensa = estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes;
        var local = LocalFonte(nomeEstacao);

        var passos = new List<string>
        {
            $"Janela: {inicio.ToData()} a {fim.ToData()} ({diasJanela} dias). Dias com dados: {diasComDados} de {diasJanela}.",
            $"Chuva acumulada na {local}: {p.ToMm()} = {p.ToLitros()} litros por metro quadrado.",
            $"Gatilho de excesso {g.ToMm()} (acima disto começa a pagar); saída {s.ToMm()} (igual ou acima disto paga o máximo).",
            p <= g
                ? $"{p.ToLitros()} ≤ {g.ToLitros()} → severidade 0%"
                : p >= s
                    ? $"{p.ToLitros()} ≥ {s.ToLitros()} → severidade 100%"
                    : $"Severidade = ({p.ToLitros()} − {g.ToLitros()}) ÷ ({s.ToLitros()} − {g.ToLitros()}) = {severidade.ToPercentagem()}",
            suspensa
                ? $"Menos de {coberturaMinima.ToPercentagem()} dos dias com dados → decisão suspensa, sem valor."
                : $"Valor = capital {capital.ToValor()} × peso {fase.PesoCapital.ToPercentagem()} × severidade {severidade.ToPercentagem()} = {valor.ToValor()} AOA" +
                  (fechada ? "" : " (provisório: a fase ainda não fechou)"),
            PassoIndice(ind, g, s)
        };

        var explicacao = estado switch
        {
            EstadoAvaliacaoFase.Fechada when p <= g => $"Choveu {p.ToMm()}, dentro do limite máximo de {g.ToMm()}: sem perda por excesso.",
            EstadoAvaliacaoFase.Fechada when p >= s => $"Choveu {p.ToMm()}, igual ou acima de {s.ToMm()}: excesso grave. Recebe o máximo da fase: {maximo.ToValor()} AOA.",
            EstadoAvaliacaoFase.Fechada => $"Choveu {p.ToMm()}, acima do gatilho de excesso de {g.ToMm()}. Recebe {valor.ToValor()} AOA.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes => $"Decisão suspensa: só há dados de {diasComDados} de {diasJanela} dias da {local} (mínimo {coberturaMinima.ToPercentagem()}).",
            _ => $"Em observação: até agora choveu {p.ToMm()} em {diasComDados} de {diasJanela} dias. Paga se ultrapassar {g.ToMm()}."
        };
        var simples = estado switch
        {
            EstadoAvaliacaoFase.Fechada when p <= g => $"Nesta fase a chuva ({p.ToMm()}) não ultrapassou o limite de excesso ({g.ToMm()}). Por isso não paga.",
            EstadoAvaliacaoFase.Fechada => $"Choveu em excesso ({p.ToMm()}, acima do gatilho de {g.ToMm()}). Por isso recebe {valor.ToValor()} AOA desta fase.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes => $"Só recebemos a chuva de {diasComDados} dos {diasJanela} dias desta fase. Sem dados suficientes a decisão fica suspensa.",
            _ => $"Até agora choveu {p.ToMm()}. Esta fase paga por excesso se passar {g.ToMm()}."
        };
        var resumo = suspensa
            ? $"{fase.Nome}: só {diasComDados} de {diasJanela} dias com dados (< {coberturaMinima.ToPercentagem()}) → decisão suspensa, sem valor"
            : $"{fase.Nome}: {p.ToMm()} acumulados (excesso); gatilho {g.ToMm()}, saída {s.ToMm()} → severidade {severidade.ToFraccao()} → " +
              $"{capital.ToValor()} × {fase.PesoCapital.ToPercentagem()} × {severidade.ToFraccao()} = {valor.ToValor()} AOA" + (fechada ? "" : " (provisório)");

        return new ResultadoFase(inicio, fim, estado, p, diasComDados, diasJanela,
            suspensa ? null : Math.Round(severidade, 4, MidpointRounding.AwayFromZero),
            maximo, fechada ? valor : null, explicacao, simples, resumo, passos, TipoIndice.ExcessoMm, p, "mm");
    }

    public static decimal Severidade(decimal p, decimal gatilho, decimal saida) =>
        p >= gatilho ? 0m : p <= saida ? 1m : (gatilho - p) / (gatilho - saida);

    /// <summary>Frase curta e técnica, guardada em AvaliacaoFase.Explicacao.</summary>
    public static string Explicacao(EstadoAvaliacaoFase estado, decimal p, decimal g, decimal s,
        decimal maximo, decimal valor, int diasComDados, int diasJanela, string nomeEstacao,
        decimal coberturaMinima = CoberturaMinima)
    {
        var chuva = $"{p.ToMm()} ({p.ToLitros()} litros por metro quadrado)";
        return estado switch
        {
            EstadoAvaliacaoFase.Fechada when p >= g =>
                $"Choveu {chuva}, {(p > g ? "acima do" : "igual ao")} gatilho de {g.ToMm()}, sem perda indemnizável.",
            EstadoAvaliacaoFase.Fechada when p <= s =>
                $"Choveu só {chuva}, igual ou abaixo de {s.ToMm()}: seca grave. Recebe o máximo da fase: {maximo.ToValor()} AOA.",
            EstadoAvaliacaoFase.Fechada =>
                $"Choveu {chuva}, abaixo do gatilho de {g.ToMm()}. Recebe {valor.ToValor()} AOA.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes =>
                $"Decisão suspensa: só há dados de {diasComDados} de {diasJanela} dias da {LocalFonte(nomeEstacao)} (mínimo {coberturaMinima.ToPercentagem()}). Nesses dias choveu {chuva}.",
            _ =>
                $"Em observação: até agora choveu {chuva} em {diasComDados} de {diasJanela} dias. Para não haver perda, a fase precisa de {g.ToMm()}."
        };
    }

    /// <summary>Frase para quem não lê números técnicos.</summary>
    public static string MensagemSimples(EstadoAvaliacaoFase estado, decimal p, decimal g, decimal s,
        int diasComDados, int diasJanela, decimal? valor)
    {
        var choveu = $"{p.ToMm()} em {diasComDados} dias — {p.ToLitros()} litros por metro quadrado";
        return estado switch
        {
            EstadoAvaliacaoFase.Fechada when p >= g =>
                $"Choveu {choveu}. Para esta fase precisávamos de pelo menos {g.ToMm()}: choveu o suficiente, por isso esta fase não paga.",
            EstadoAvaliacaoFase.Fechada =>
                $"Choveu {choveu}. Para esta fase precisávamos de pelo menos {g.ToMm()}: " +
                $"{(p <= s ? "choveu muito pouco, foi seca grave" : p < g / 2 ? "choveu menos de metade" : "choveu menos do que o necessário")}. " +
                $"Por isso recebe {(valor ?? 0m).ToValor()} AOA desta fase.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes =>
                $"Só recebemos a chuva de {diasComDados} dos {diasJanela} dias desta fase ({p.ToMm()}, {p.ToLitros()} litros por metro quadrado). Sem dados suficientes não podemos decidir: a decisão fica suspensa (não é zero).",
            _ =>
                $"Até agora choveu {p.ToMm()} em {diasComDados} de {diasJanela} dias — {p.ToLitros()} litros por metro quadrado. Esta fase precisa de pelo menos {g.ToMm()}."
        };
    }

    /// <summary>Uma linha por fase: "Fase 2: choveu 44 mm; gatilho 90, saída 30 → severidade (90−44)/(90−30)=0,77 → 500 000 × 60% × 0,77 = 230 000 AOA".</summary>
    public static string PassoResumo(FaseCobertura f, EstadoAvaliacaoFase estado, decimal p, decimal capital,
        decimal severidade, decimal valor, int diasComDados, int diasJanela, decimal coberturaMinima = CoberturaMinima)
    {
        var (g, s) = (f.GatilhoMm, f.SaidaMm);
        if (estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes)
            return $"{f.Nome}: só {diasComDados} de {diasJanela} dias com dados (< {coberturaMinima.ToPercentagem()}) → decisão suspensa, sem valor";

        var conta = p >= g
            ? $"choveu {p.ToMm()}; gatilho {g.ToLitros()} → choveu o suficiente, severidade 0 → 0 AOA"
            : p <= s
                ? $"choveu {p.ToMm()}; saída {s.ToLitros()} → severidade 1 → {capital.ToValor()} × {f.PesoCapital.ToPercentagem()} × 1 = {valor.ToValor()} AOA"
                : $"choveu {p.ToMm()}; gatilho {g.ToLitros()}, saída {s.ToLitros()} → severidade ({g.ToLitros()}−{p.ToLitros()})/({g.ToLitros()}−{s.ToLitros()})=" +
                  $"{severidade.ToFraccao()} → {capital.ToValor()} × {f.PesoCapital.ToPercentagem()} × {severidade.ToFraccao()} = {valor.ToValor()} AOA";

        return $"{f.Nome}: {conta}" + (estado == EstadoAvaliacaoFase.Fechada ? "" : " (provisório)");
    }

    private static decimal Arredondar(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
