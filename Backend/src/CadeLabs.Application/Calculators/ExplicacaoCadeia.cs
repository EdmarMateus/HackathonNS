using System.Globalization;
using System.Text;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Calculators;

/// <summary>Monta a explicação em cadeia (T5/P3b). Puro: recebe a entidade e as entradas guardadas, não lê a base.</summary>
public static class ExplicacaoCadeia
{
    public const decimal VariacaoMm = 10m;
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

    public static string AvisoRiscoBase(string fonte) =>
        $"Este seguro paga conforme a chuva medida em {fonte}, e não a chuva que cai exactamente na sua lavra. " +
        "Por isso pode ter perdas e não receber, ou receber sem ter perdas.";

    public static ExplicacaoCadeiaResponse Evento(EventoSinistro e, EntradasSinistro entradas, SnapshotRegras snapshot)
    {
        var res = SinistroCalculator.Avaliar(entradas);
        var sens = new[] { -VariacaoMm, VariacaoMm }.Select(d =>
        {
            var chuva = Math.Max(0m, entradas.ChuvaMm + d);
            var r = SinistroCalculator.Avaliar(entradas with { ChuvaMm = chuva });
            return new SensibilidadeResponse($"{(d < 0 ? "−" : "+")}{VariacaoMm:0} mm", chuva, r.Nivel, r.Valor, r.Estado.ToString());
        }).ToList();
        var limites = entradas.Excesso is { } x
            ? new[] { x.GatilhoPctNormal, x.SaidaPctNormal }
            : entradas.Niveis.Select(n => n.LimitePctNormal).ToArray();
        var distancia = limites.Min(l => Math.Abs(entradas.ChuvaMm - l / 100m * entradas.NormalMm));
        var margem = new MargemErroResponse(entradas.MargemErroMm, res.Limitrofe, Arredondamento.Mm(distancia),
            res.Limitrofe
                ? $"Limítrofe: a chuva fica a {Arredondamento.Mm(distancia):0.0} mm de um limite, menos do que a margem de erro de {entradas.MargemErroMm:0.0} mm. Decide uma pessoa."
                : $"A chuva fica a {Arredondamento.Mm(distancia):0.0} mm do limite mais próximo, mais do que a margem de erro de {entradas.MargemErroMm:0.0} mm.");
        var regra = entradas.Excesso is { } ex
            ? $"Excesso de chuva: acima de {ex.GatilhoPctNormal:0.##} % da normal começa a pagar, em linha recta até {ex.SaidaPctNormal:0.##} % " +
              "(paga o capital todo), nunca acima do capital restante."
            : "Pior nível atingido: chuva ≤ limite % da normal → paga a % do capital desse nível, nunca acima do capital restante. " +
                    string.Join("; ", entradas.Niveis.Select(n => $"nível {n.Nivel}: ≤ {n.LimitePctNormal:0.##} % → {n.CapitalPct:0.##} %"));
        var fonte = e.OrigemDados == OrigensDadosEvento.Manual ? $"{e.Fonte} (manual: valores indicados no pedido)" : e.Fonte;
        return Montar("evento", e.Id, new MedidoResponse(fonte, e.FonteVersao, e.MedidoEm ?? e.JanelaFim, e.ChuvaMm, e.NormalMm), regra,
            Parametros(snapshot), new ResultadoCadeiaResponse(res.Valor, "AOA", $"Valor calculado ({e.Estado}); nível {res.Nivel?.ToString() ?? "nenhum"}."),
            sens, margem, AvisoRiscoBase(e.Fonte));
    }

    public static ExplicacaoCadeiaResponse Proposta(Proposta p, SnapshotRegras snapshot, IReadOnlyList<string> passos) =>
        Montar("proposta", p.Id, null, "Prémio = prémio puro + margem + imposto (passos abaixo), fixado até " + p.ExpiraEm.ToString("yyyy-MM-dd") + ".",
            Parametros(snapshot), new ResultadoCadeiaResponse(p.PremioTotal, "AOA", "Prémio total. " + string.Join(" ", passos)),
            [], SemMedicao(), AvisoRiscoBase("na fonte indicada na proposta"));

    /// <summary>Cotação sem proposta: o prémio que seria fixado agora (nada é gravado). Sem prémio se não for elegível.</summary>
    public static ExplicacaoCadeiaResponse Cotacao(CotacaoResponse c, SnapshotRegras snapshot)
    {
        var regra = c.Premio is null
            ? "Não elegível: " + string.Join(" ", c.MotivosRecusa)
            : $"Prémio do produto {c.Produto?.Nome} para o capital de {c.Capital.ToString("0.00", CultureInfo.InvariantCulture)} AOA (passos abaixo). " +
              "É uma simulação: o prémio só fica fixado ao pedir a proposta.";
        var resultado = new ResultadoCadeiaResponse(c.Premio?.Total ?? 0m, "AOA",
            c.Premio is null ? "Sem prémio: a parcela não é elegível." : "Prémio total. " + string.Join(" ", c.Premio.Passos));
        return Montar("cotacao", c.Produto?.Id ?? Guid.Empty, null, regra, Parametros(snapshot), resultado, [], SemMedicao(),
            c.AvisoRiscoBase);
    }

    public static ExplicacaoCadeiaResponse Apolice(Apolice a, SnapshotRegras snapshot, IReadOnlyList<EventoSinistro> eventos)
    {
        var pago = eventos.Where(e => e.Estado == Domain.Enums.EstadoEventoSinistro.Pago).Sum(e => e.ValorCalculado);
        return Montar("apolice", a.Id, null,
            $"Apólice {a.Numero}: capital {a.Capital.ToString("0.00", CultureInfo.InvariantCulture)} AOA; cada evento paga a % do capital do nível atingido, até esgotar o capital.",
            Parametros(snapshot), new ResultadoCadeiaResponse(a.Capital - eventos
                .Where(e => e.Estado is Domain.Enums.EstadoEventoSinistro.Aprovado or Domain.Enums.EstadoEventoSinistro.Pago
                    or Domain.Enums.EstadoEventoSinistro.Confirmado or Domain.Enums.EstadoEventoSinistro.EmRevisao).Sum(e => e.ValorCalculado), "AOA",
                $"Capital restante. {eventos.Count} evento(s); pagamento recebido: {pago.ToString("0.00", CultureInfo.InvariantCulture)} AOA."),
            [], SemMedicao(), AvisoRiscoBase("na fonte da apólice"));
    }

    private static MargemErroResponse SemMedicao() =>
        new(null, false, null, "Ainda sem medição: a margem de erro aplica-se quando houver chuva medida (ver os eventos).");

    private static IReadOnlyList<ParametroUsadoResponse> Parametros(SnapshotRegras s) =>
        s.Parametros.Select(p => new ParametroUsadoResponse(p.Codigo, p.Versao, p.Estado.ToString(), p.Valor, p.Unidade)).ToList();

    private static ExplicacaoCadeiaResponse Montar(string tipo, Guid id, MedidoResponse? medido, string regra,
        IReadOnlyList<ParametroUsadoResponse> parametros, ResultadoCadeiaResponse resultado, IReadOnlyList<SensibilidadeResponse> sens,
        MargemErroResponse margem, string aviso)
    {
        var t = new StringBuilder();
        t.AppendLine(medido is null ? "1. Medido: ainda sem medição."
            : $"1. Medido: {medido.ChuvaMm?.ToString("0.0", Pt)} mm de chuva acumulada (normal {medido.NormalMm?.ToString("0.0", Pt)} mm), fonte {medido.Fonte}" +
              $"{(medido.Versao is null ? "" : $" versão {medido.Versao}")}, até {medido.Data:yyyy-MM-dd}.");
        t.AppendLine($"2. Regra: {regra}");
        t.AppendLine($"3. Parâmetros usados: {(parametros.Count == 0 ? "nenhum registado (apólice antiga)." : string.Join("; ", parametros.Select(p => $"{p.Codigo} v{p.Versao} = {p.Valor.ToString("0.####", Pt)} {p.Unidade} ({p.Estado})")))}");
        t.AppendLine($"4. Resultado: {resultado.Valor.ToString("0.00", Pt)} {resultado.Unidade}. {resultado.Descricao}");
        t.AppendLine(sens.Count == 0 ? "5. Com ±10 mm: não se aplica (este número não depende da chuva medida)."
            : "5. Com ±10 mm: " + string.Join("; ", sens.Select(x => $"{x.Cenario} ({x.ChuvaMm.ToString("0.0", Pt)} mm) → {x.Valor.ToString("0.00", Pt)} AOA, {x.Estado}")));
        t.AppendLine($"6. Margem de erro: {margem.Explicacao}");
        t.Append($"7. Risco de base: {aviso}");
        return new ExplicacaoCadeiaResponse(tipo, id, medido, regra, parametros, resultado, sens, margem, aviso, t.ToString());
    }
}
