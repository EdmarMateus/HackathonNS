using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Subscricao;

/// <summary>Factos sobre o pedido, já medidos. Nada aqui se calcula: a decisão está em <see cref="CondicoesSubscricao"/>.</summary>
public record FactosSubscricao
{
    public bool ClienteIdentificado { get; init; }
    public bool TemLocalizacao { get; init; }
    public bool TemPoligono { get; init; }
    /// <summary>Província do piloto onde está o ponto; nula fora delas.</summary>
    public Provincia? Provincia { get; init; }
    public bool NaMascaraAgricola { get; init; }
    public bool MascaraSoProvincia { get; init; }
    public bool TemParametros { get; init; }
    public decimal AreaDeclaradaHa { get; init; }
    /// <summary>Área do polígono desenhado; num ponto, a do polígono da máscara onde caiu.</summary>
    public decimal? AreaMedidaHa { get; init; }
    public decimal ToleranciaAreaPct { get; init; }
    public EstadoLocalizacao EstadoRisco { get; init; }
    public string NotaRisco { get; init; } = string.Empty;
    public DateOnly Hoje { get; init; }
    public DateOnly PeriodoInicio { get; init; }
    public int FechoDias { get; init; }
    public bool VendaSuspensa { get; init; }
    public decimal Capital { get; init; }
    public decimal AcumuladoCelula { get; init; }
    public decimal LimiteCelula { get; init; }
    public decimal AcumuladoRegiao { get; init; }
    public decimal LimiteRegiao { get; init; }
    public decimal TaxaComercialPct { get; init; }
    public decimal TaxaMaximaPct { get; init; }
    /// <summary>Nulo na simulação.</summary>
    public bool? CondicoesAceites { get; init; }
    public bool? PremioPago { get; init; }
}

/// <summary>
/// Regras de subscrição do Anexo A.4. A apólice só é emitida com todas cumpridas; cada falha diz o motivo em palavras do cliente. Função pura.
/// </summary>
public static class CondicoesSubscricao
{
    public const string Cliente = "CLIENTE_NAO_IDENTIFICADO";
    public const string Localizacao = "PARCELA_SEM_LOCALIZACAO";
    public const string Provincia = "FORA_DAS_PROVINCIAS";
    public const string Mascara = "FORA_DA_AREA_AGRICOLA";
    public const string Parametros = "CULTURA_SEM_PARAMETROS";
    public const string Area = "AREA_ACIMA_DA_MEDIDA";
    public const string Dados = "DADOS_INSUFICIENTES";
    public const string Revisao = "REVISAO_TECNICA";
    public const string Venda = "VENDA_FECHADA";
    public const string AcumulacaoCelula = "ACUMULACAO_CELULA";
    public const string AcumulacaoRegiao = "ACUMULACAO_REGIAO";
    public const string Taxa = "TAXA_ACIMA_DO_MAXIMO";
    public const string Aceitacao = "CONDICOES_NAO_ACEITES";
    public const string Pagamento = "PREMIO_NAO_CONFIRMADO";

    public static IReadOnlyList<CondicaoSubscricao> Avaliar(FactosSubscricao f)
    {
        var l = new List<CondicaoSubscricao>();
        void C(string codigo, string descricao, bool? ok, string sim, string nao) => l.Add(new(codigo, descricao, ok, ok == false ? nao : sim));

        C(Cliente, "Cliente identificado", f.ClienteIdentificado, "Nome e NIF registados.", "Falta o nome ou o NIF do cliente.");
        C(Localizacao, "Parcela marcada no mapa", f.TemLocalizacao, f.TemPoligono ? "Polígono desenhado." : "Ponto marcado.",
            "Marque a sua lavra no mapa (um ponto ou o contorno).");
        if (!f.TemLocalizacao) return Fechar();
        C(Provincia, "Dentro das províncias do piloto", f.Provincia is not null, $"A lavra fica em {f.Provincia?.GetDescription()}.",
            "A lavra fica fora da Huíla, do Cuanza-Sul e do Icolo e Bengo: o seguro ainda não chega aí.");
        if (f.Provincia is null) return Fechar();
        C(Mascara, "Dentro da área agrícola (GGPEN)", f.NaMascaraAgricola,
            f.MascaraSoProvincia ? "Dentro da camada do GGPEN. Essa camada só tem o contorno da província: não confirma que o terreno é cultivado." : "Dentro de uma área cultivada do GGPEN.",
            "O ponto não está em nenhuma área agrícola do mapa do GGPEN.");
        C(Parametros, "Cultura e região com condições definidas", f.TemParametros, "Período e custo de produção definidos.",
            "Ainda não há período de cobertura ou custo de produção para esta cultura nesta província.");
        if (!f.TemParametros) return Fechar();
        var maxima = (f.AreaMedidaHa ?? 0m) * (1m + f.ToleranciaAreaPct / 100m);
        C(Area, "Área declarada compatível com a medida", f.AreaMedidaHa is not null && f.AreaDeclaradaHa <= maxima,
            f.TemPoligono ? $"Declarada {f.AreaDeclaradaHa.ToArea()} ha, medida {f.AreaMedidaHa?.ToArea()} ha."
                : $"Declarada {f.AreaDeclaradaHa.ToArea()} ha. Só há um ponto: desenhe o contorno para confirmar a área.",
            $"Declarou {f.AreaDeclaradaHa.ToArea()} ha, mas o mapa mede {(f.AreaMedidaHa ?? 0m).ToArea()} ha (aceita-se até {maxima.ToArea()} ha). Corrija a área ou o desenho.");
        C(Dados, "Dados de chuva suficientes", f.EstadoRisco != EstadoLocalizacao.DadosInsuficientes, "Série histórica suficiente.",
            $"Não há dados de chuva suficientes para esta zona. {f.NotaRisco}".TrimEnd());
        if (f.EstadoRisco == EstadoLocalizacao.DadosInsuficientes) return Fechar();
        C(Revisao, "Localização sem revisão técnica", f.EstadoRisco != EstadoLocalizacao.RevisaoTecnica, "As fontes de chuva são consistentes.",
            $"Esta zona está em revisão técnica: as fontes de chuva não concordam e a venda está bloqueada. {f.NotaRisco}".TrimEnd());
        var fecho = f.PeriodoInicio.AddDays(-f.FechoDias);
        C(Venda, "Dentro da janela de vendas", !f.VendaSuspensa && f.Hoje <= fecho, $"Pode aderir até {fecho.ToData()}.",
            f.VendaSuspensa ? "A NOSSA suspendeu as vendas por agora." : $"As adesões para a cobertura que começa a {f.PeriodoInicio.ToData()} fecharam a {fecho.ToData()}.");
        C(Taxa, "Prémio dentro do máximo", f.TaxaComercialPct <= f.TaxaMaximaPct, $"O prémio é {f.TaxaComercialPct:0.0} % do capital (máximo {f.TaxaMaximaPct:0.##} %).",
            $"Nas condições-padrão o prémio seria {f.TaxaComercialPct:0.0} % do capital, acima do máximo de {f.TaxaMaximaPct:0.##} %. Escolha uma das alternativas.");
        C(AcumulacaoCelula, "Limite de capital na zona", f.AcumuladoCelula + f.Capital <= f.LimiteCelula, "Ainda há capacidade nesta zona.",
            $"O limite de capital desta zona (célula de 0,05°) fica ultrapassado: {(f.AcumuladoCelula + f.Capital).ToValor()} de {f.LimiteCelula.ToValor()} Kz.");
        C(AcumulacaoRegiao, "Limite de capital na província", f.AcumuladoRegiao + f.Capital <= f.LimiteRegiao, "Ainda há capacidade na província.",
            $"O limite de capital da província fica ultrapassado: {(f.AcumuladoRegiao + f.Capital).ToValor()} de {f.LimiteRegiao.ToValor()} Kz.");
        return Fechar();

        IReadOnlyList<CondicaoSubscricao> Fechar()
        {
            C(Aceitacao, "Condições aceites", f.CondicoesAceites, f.CondicoesAceites is null ? "Aceita as condições no passo seguinte." : "Condições aceites.", "Falta aceitar as condições.");
            C(Pagamento, "Prémio pago", f.PremioPago, f.PremioPago is null ? "Paga o prémio depois de aceitar." : "Prémio recebido (simulação).", "Falta receber o prémio.");
            return l;
        }
    }

    public static IReadOnlyList<CondicaoSubscricao> Falhas(IEnumerable<CondicaoSubscricao> condicoes) => condicoes.Where(c => c.Cumprida == false).ToList();
}
