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
    string? MotivoSuspensao);

public record ResultadoSinistro(int? Nivel, decimal ValorBruto, decimal Valor, decimal CapitalRestante, EstadoEventoSinistro Estado,
    bool Limitrofe, IReadOnlyList<string> Motivos, IReadOnlyList<string> Passos);

/// <summary>
/// Decisão de um evento de seca (P6). Função pura, sem relógio nem base de dados.
/// Valor = % do capital do pior nível atingido × capital, nunca acima do capital restante. Ordem das regras:
/// suspensão → janela aberta (Avaliacao) → sem nível (Rejeitado) → capital esgotado, divergência, preliminar ou limítrofe
/// (EmRevisao) → acima do limiar (Confirmado, vai ao Operador) → senão Aprovado automaticamente.
/// </summary>
public static class SinistroCalculator
{
    public static ResultadoSinistro Avaliar(EntradasSinistro e)
    {
        var niveis = NivelSeveridade.Validar(e.Niveis);
        var passos = new List<string>();
        var motivos = new List<string>();
        var restante = Math.Max(0m, e.Capital - e.CapitalJaComprometido);
        var pct = e.NormalMm > 0 ? e.ChuvaMm / e.NormalMm * 100m : 0m;
        passos.Add($"Chuva acumulada {Arredondamento.Mm(e.ChuvaMm):0.0} mm = {Arredondamento.Mm(pct):0.0} % da normal de {Arredondamento.Mm(e.NormalMm):0.0} mm.");

        var nivel = NivelSeveridade.Atingido(niveis, e.ChuvaMm, e.NormalMm);
        var bruto = nivel is null ? 0m : nivel.CapitalPct / 100m * e.Capital;
        var valor = Arredondamento.Aoa(Math.Min(bruto, restante));
        passos.Add(nivel is null
            ? "Nenhum nível atingido: sem valor calculado."
            : $"Nível {nivel.Nivel} (≤ {nivel.LimitePctNormal:0.##} % da normal): {nivel.CapitalPct:0.##} % × {e.Capital:0.00} AOA = {Arredondamento.Aoa(bruto):0.00} AOA.");
        if (nivel is not null)
            passos.Add($"Capital restante {Arredondamento.Aoa(restante):0.00} AOA: valor calculado {valor:0.00} AOA.");

        // Limítrofe: a chuva fica a menos de uma margem de erro de algum limite de nível.
        var limitrofe = niveis.Any(n => Math.Abs(e.ChuvaMm - n.LimitePctNormal / 100m * e.NormalMm) <= e.MargemErroMm);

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
        else if (nivel is null)
        {
            estado = limitrofe ? EstadoEventoSinistro.EmRevisao : EstadoEventoSinistro.Rejeitado;
            motivos.Add(limitrofe ? "Limítrofe: perto de um limite, dentro da margem de erro." : "A chuva não ficou abaixo de nenhum limite.");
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
