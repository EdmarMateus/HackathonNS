using System.Globalization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Services;

/// <summary>Explica ao agricultor, em palavras simples, a chuva do ciclo face ao que a cultura precisa.</summary>
internal static class TextosAguaCultura
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

    private static string Dia(DateOnly d) => ClimaMensalService.Dia(d);

    private static string Mm(decimal v) => $"{Math.Round(v, MidpointRounding.AwayFromZero):0} mm";

    private static string Artigo(Cultura c) => c == Cultura.BatataDoce ? "a" : "o";

    public static string Titulo(SituacaoAgua s, Cultura c)
    {
        var cultura = $"{Artigo(c)} {c.GetDescription().ToLowerInvariant()}";
        return s switch
        {
            SituacaoAgua.Abaixo => $"Costuma faltar chuva para {cultura}",
            SituacaoAgua.PoucoAbaixo => $"Costuma chover um pouco menos do que {cultura} precisa",
            SituacaoAgua.Dentro => $"Costuma chover o que {cultura} precisa",
            SituacaoAgua.PoucoAcima => $"Costuma chover um pouco mais do que {cultura} precisa",
            _ => $"Costuma chover mais do que {cultura} precisa"
        };
    }

    public static IReadOnlyList<string> Explicar(Cultura c, NecessidadeAgua n, ChuvaNoCiclo e, IReadOnlyList<ChuvaNoCiclo> epocas, IntervaloDatasResponse cobertura,
        TipoFonteAgua? agua, bool? todoOAno)
    {
        var cultura = c.GetDescription().ToLowerInvariant();
        var l = new List<string>
        {
            $"Se semear a {Dia(e.Sementeira)}, colhe por volta de {Dia(e.Colheita)} ({n.CicloDias} dias). Somando a chuva de todos esses dias dá, em média, {Mm(e.TotalMm)}.",
            $"Do princípio ao fim, {Artigo(c)} {cultura} precisa de {n.MinMm:0} a {Mm(n.MaxMm)}. É a soma do ciclo inteiro, não de um mês. {Diferenca(e, n)}",
            Conselho(e.Situacao),
            $"Nem todos os anos são iguais: em {e.Anos} anos, {Vezes(e.AnosAbaixo)} choveu menos do que o mínimo e {Vezes(e.AnosAcima)} mais do que o máximo."
        };
        if (!e.ATempo) l.Add("Atenção: a soma pode chegar, mas a chuva costuma vir tarde para uma das fases da planta.");

        var boas = epocas.Where(x => x.Fiavel).ToList();
        if (boas.Count > 0)
            l.Add($"Só pela chuva, as datas mais seguras para semear são por volta de: {string.Join(", ", boas.Select(x => Dia(x.Sementeira)))}. A média fica dentro do que a planta precisa e só falta chuva em 1 de cada 5 anos, ou menos.");
        else if (epocas.Where(x => x.ATempo).OrderBy(x => Desvio(x.TotalMm, n)).ThenBy(x => x.AnosAbaixo).FirstOrDefault() is { } perto)
            l.Add($"Nenhuma das datas comparadas é segura todos os anos. A que, em média, menos se afasta é a sementeira por volta de {Dia(perto.Sementeira)}, com {Mm(perto.TotalMm)}.");
        else
            l.Add("Em nenhuma das datas comparadas a chuva costuma chegar a tempo em todas as fases da planta.");
        l.Add($"O seguro conta só a chuva de {Dia(cobertura.Inicio)} a {Dia(cobertura.Fim)}. Se semear antes, as primeiras semanas ficam sem cobertura.");
        l.Add(Agua(agua, todoOAno, e.Situacao));
        return l;
    }

    private static decimal Desvio(decimal mm, NecessidadeAgua n) => mm < n.MinMm ? n.MinMm - mm : Math.Max(0m, mm - n.MaxMm);

    private static string Diferenca(ChuvaNoCiclo e, NecessidadeAgua n)
    {
        var d = Desvio(e.TotalMm, n);
        if (d == 0m) return $"Os {Mm(e.TotalMm)} ficam dentro.";
        var (limite, nome, lado) = e.TotalMm < n.MinMm ? (n.MinMm, "mínimo", "abaixo") : (n.MaxMm, "máximo", "acima");
        return $"Os {Mm(e.TotalMm)} ficam {Mm(d)} {lado} do {nome} ({(d / limite * 100m).ToString("0.#", Pt)} %).";
    }

    private static string Conselho(SituacaoAgua s) => s switch
    {
        SituacaoAgua.Abaixo => "É uma diferença grande: sem rega, a colheita corre risco mesmo num ano normal. Veja outra data, outra cultura ou uma fonte de água.",
        SituacaoAgua.PoucoAbaixo => "É uma diferença pequena: num ano normal a planta pode aguentar, mas uma semana seca pesa mais. Ter como regar ajuda.",
        SituacaoAgua.Dentro => "Num ano normal a chuva chega sem ser demais.",
        SituacaoAgua.PoucoAcima => "É uma diferença pequena e não quer dizer que a lavra alague: parte da água escorre. Escolha terreno que escoe bem.",
        _ => "Não quer dizer que a lavra alague, porque parte da água escorre, mas evite baixas e abra valas para a água sair."
    };

    private static string Vezes(int n) => n switch { 0 => "nunca", 1 => "1 vez", _ => $"{n} vezes" };

    private static string Agua(TipoFonteAgua? agua, bool? todoOAno, SituacaoAgua s)
    {
        if (agua is null) return "Não indicou se tem rio, poço ou furo perto. Acrescente-o na parcela: ajuda a perceber se consegue regar quando a chuva falhar.";
        if (agua == TipoFonteAgua.SoChuva) return "Indicou que só depende da chuva: se ela falhar, não tem com que regar.";
        var r = $"Indicou que tem água perto ({agua.Value.GetDescription().ToLowerInvariant()})";
        r += todoOAno switch { true => ", que dura todo o ano: pode regar se a chuva falhar.", false => ", mas não dura todo o ano: pode faltar quando mais precisa.", _ => ": confirme se dura todo o ano." };
        if (s is SituacaoAgua.PoucoAcima or SituacaoAgua.Acima) r += " Com chuva a mais, afaste a cultura das margens.";
        return r + " O seguro continua a pagar só pela chuva medida.";
    }
}
