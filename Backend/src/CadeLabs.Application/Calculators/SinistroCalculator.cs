using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Entradas do cálculo de um evento: tudo o que decide fica guardado (EntradasJson) para o recálculo dar o mesmo valor.</summary>
public record EntradasSinistro(
    decimal Capital,
    decimal CapitalJaComprometido,
    decimal ChuvaMm,
    decimal? ChuvaConfirmacaoMm,
    decimal NormalMm,
    IReadOnlyList<NivelSeveridade> Niveis,
    decimal MargemErroMm,
    decimal ToleranciaFontesMm,
    decimal LimiarAprovacaoAutomaticaAoa,
    EstadoConsensoJanela Consenso,
    bool JanelaFechada,
    string? MotivoSuspensao,
    RegraExcesso? Excesso = null);

/// <summary>
/// Regra de excesso de chuva (produto com RiscoCoberto.ExcessoChuva): abaixo do gatilho não paga; entre o gatilho e a saída paga
/// em linha recta; na saída ou acima paga o capital todo. Os dois em % da normal, lidos dos parâmetros EXCESSO_*.
/// </summary>
public record RegraExcesso(decimal GatilhoPctNormal, decimal SaidaPctNormal)
{
    public const string Invalida = "REGRA_EXCESSO_INVALIDA";

    public void Validar()
    {
        if (GatilhoPctNormal <= 0 || SaidaPctNormal <= GatilhoPctNormal)
            throw new Domain.Exceptions.ValidacaoException(Invalida, "excesso",
                "O gatilho de excesso tem de ser positivo e a saída tem de ficar acima do gatilho (% da normal).");
    }
}

public record ResultadoSinistro(int? Nivel, decimal ValorBruto, decimal Valor, decimal CapitalRestante, EstadoEventoSinistro Estado,
    bool Limitrofe, IReadOnlyList<string> Motivos, IReadOnlyList<string> Passos);

/// <summary>
/// Decisão de um evento de seca ou, com <see cref="EntradasSinistro.Excesso"/>, de excesso de chuva (P6). Função pura, sem relógio nem base de dados.
/// Valor = % do capital do pior nível atingido × capital, nunca acima do capital restante. Ordem das regras:
/// suspensão → janela aberta (Avaliacao) → sem nível (Rejeitado) → capital esgotado, divergência, preliminar ou limítrofe
/// (EmRevisao) → acima do limiar (Confirmado, vai ao Operador) → senão Aprovado automaticamente.
/// </summary>
public static class SinistroCalculator
{
    public static ResultadoSinistro Avaliar(EntradasSinistro e)
    {
        var passos = new List<string>();
        var motivos = new List<string>();
        var restante = Math.Max(0m, e.Capital - e.CapitalJaComprometido);
        var pct = e.NormalMm > 0 ? e.ChuvaMm / e.NormalMm * 100m : 0m;
        passos.Add($"Chuva acumulada {Arredondamento.Mm(e.ChuvaMm):0.0} mm = {Arredondamento.Mm(pct):0.0} % da normal de {Arredondamento.Mm(e.NormalMm):0.0} mm.");

        NivelSeveridade? nivel = null;
        decimal bruto;
        bool atingido;
        IReadOnlyList<decimal> limitesMm;
        if (e.Excesso is { } x)
        {
            x.Validar();
            var fraccao = Math.Clamp((pct - x.GatilhoPctNormal) / (x.SaidaPctNormal - x.GatilhoPctNormal), 0m, 1m);
            atingido = fraccao > 0;
            bruto = fraccao * e.Capital;
            limitesMm = [x.GatilhoPctNormal / 100m * e.NormalMm, x.SaidaPctNormal / 100m * e.NormalMm];
            passos.Add(!atingido
                ? $"Excesso: {Arredondamento.Mm(pct):0.0} % não passa o gatilho de {x.GatilhoPctNormal:0.##} % da normal: sem valor calculado."
                : $"Excesso: ({Arredondamento.Mm(pct):0.0} % − {x.GatilhoPctNormal:0.##} %) ÷ ({x.SaidaPctNormal:0.##} % − {x.GatilhoPctNormal:0.##} %) " +
                  $"= {fraccao * 100m:0.##} % do capital (máximo na saída) × {e.Capital:0.00} AOA = {Arredondamento.Aoa(bruto):0.00} AOA.");
        }
        else
        {
            var niveis = NivelSeveridade.Validar(e.Niveis);
            nivel = NivelSeveridade.Atingido(niveis, e.ChuvaMm, e.NormalMm);
            atingido = nivel is not null;
            bruto = nivel is null ? 0m : nivel.CapitalPct / 100m * e.Capital;
            limitesMm = niveis.Select(n => n.LimitePctNormal / 100m * e.NormalMm).ToList();
            passos.Add(nivel is null
                ? "Nenhum nível atingido: sem valor calculado."
                : $"Nível {nivel.Nivel} (≤ {nivel.LimitePctNormal:0.##} % da normal): {nivel.CapitalPct:0.##} % × {e.Capital:0.00} AOA = {Arredondamento.Aoa(bruto):0.00} AOA.");
        }
        var valor = Arredondamento.Aoa(Math.Min(bruto, restante));
        if (atingido)
            passos.Add($"Capital restante {Arredondamento.Aoa(restante):0.00} AOA: valor calculado {valor:0.00} AOA.");

        // Limítrofe: a chuva fica a menos de uma margem de erro de algum limite (níveis; ou gatilho e saída no excesso).
        var limitrofe = limitesMm.Any(l => Math.Abs(e.ChuvaMm - l) <= e.MargemErroMm);

        EstadoEventoSinistro estado;
        if (!string.IsNullOrWhiteSpace(e.MotivoSuspensao))
        {
            estado = EstadoEventoSinistro.Suspenso;
            motivos.Add($"Suspenso: {e.MotivoSuspensao}. Sem ordem de pagamento.");
        }
        else if (!e.JanelaFechada)
        {
            estado = EstadoEventoSinistro.Avaliacao;
            motivos.Add("A janela de observação ainda não fechou.");
        }
        else if (!atingido)
        {
            estado = limitrofe ? EstadoEventoSinistro.EmRevisao : EstadoEventoSinistro.Rejeitado;
            motivos.Add(limitrofe ? "Limítrofe: perto de um limite, dentro da margem de erro."
                : e.Excesso is null ? "A chuva não ficou abaixo de nenhum limite." : "A chuva não passou o gatilho de excesso.");
        }
        else
        {
            if (restante <= 0) motivos.Add("Capital esgotado: já não há capital restante nesta apólice.");
            if (e.Consenso == EstadoConsensoJanela.Divergente
                || e.ChuvaConfirmacaoMm is { } c && Math.Abs(c - e.ChuvaMm) > e.ToleranciaFontesMm)
                motivos.Add($"Fontes divergentes (tolerância {e.ToleranciaFontesMm:0.0} mm).");
            if (e.Consenso == EstadoConsensoJanela.Preliminar) motivos.Add("Dados preliminares.");
            if (limitrofe) motivos.Add($"Limítrofe: a chuva fica a menos de {e.MargemErroMm:0.0} mm (margem de erro) de um limite.");
            if (motivos.Count > 0) estado = EstadoEventoSinistro.EmRevisao;
            else if (valor > e.LimiarAprovacaoAutomaticaAoa)
            {
                estado = EstadoEventoSinistro.Confirmado;
                motivos.Add($"Confirmado, mas acima do limite de aprovação automática ({e.LimiarAprovacaoAutomaticaAoa:0.00} AOA): vai ao Operador.");
            }
            else
            {
                estado = EstadoEventoSinistro.Aprovado;
                motivos.Add("Confirmado e dentro do limite: aprovado automaticamente.");
            }
        }
        return new ResultadoSinistro(nivel?.Nivel, Arredondamento.Aoa(bruto), valor, Arredondamento.Aoa(restante), estado, limitrofe, motivos, passos);
    }
}
