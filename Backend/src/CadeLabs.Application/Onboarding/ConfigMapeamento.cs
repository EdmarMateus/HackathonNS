using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Onboarding;

/// <summary>Uma linha por observação (estação, data, valor) ou dias em colunas (estação, ano, mês, D1…D31).</summary>
public enum LayoutTabela { Longo = 1, Largo = 2 }

/// <summary>Em que se mede a coluna de valor. No JSON: "mm", "mm_dia", "polegadas", "acumulado_desde_00h".</summary>
[JsonConverter(typeof(UnidadeValorJsonConverter))]
public enum UnidadeValor
{
    /// <summary>Milímetros no período da linha.</summary>
    Mm = 1,
    /// <summary>Milímetros por dia (taxa): multiplica-se pelo número de dias do período.</summary>
    MmDia = 2,
    /// <summary>Polegadas no período (× 25,4).</summary>
    Polegadas = 3,
    /// <summary>Leituras sub-diárias acumuladas desde as 00h locais (recomeça a zero todos os dias): exige desacumulação.</summary>
    AcumuladoDesde00h = 4
}

/// <summary>Como se juntam várias leituras do mesmo dia de observação.</summary>
public enum RegraAcumulacao
{
    /// <summary>Soma os incrementos do dia (leituras sub-diárias, ou incrementos da desacumulação).</summary>
    Soma = 1,
    /// <summary>Espera uma leitura por dia; mais de uma é erro.</summary>
    Nenhuma = 2
}

/// <summary>A que dia se refere um valor diário com data mas sem hora.</summary>
public enum DataDoValor
{
    /// <summary>A data é o dia de observação.</summary>
    InicioDoDia = 1,
    /// <summary>A data é o dia da leitura, que fecha o dia anterior (ex.: pluviómetro lido às 09h de D+1 → valor de D).</summary>
    FimDoDia = 2
}

public record ColunasMapeamento
{
    public string? Estacao { get; init; }
    public string? Data { get; init; }
    public string? Hora { get; init; }
    public string? Valor { get; init; }
    public string? Ano { get; init; }
    public string? Mes { get; init; }
    public string? Latitude { get; init; }
    public string? Longitude { get; init; }
    public string? Altitude { get; init; }
}

/// <summary>Uma estação tal como a fonte a chama, e o local de observação correspondente.</summary>
public record EstacaoMapeada
{
    /// <summary>Código do LocalObservacao (único no sistema). Por omissão, o código da fonte.</summary>
    public string? Codigo { get; init; }
    public TipoLocalObservacao Tipo { get; init; } = TipoLocalObservacao.Estacao;
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public double? Altitude { get; init; }
    public Provincia? Provincia { get; init; }
}

/// <summary>
/// ConfigJson de um MapeamentoFonte: tudo o que é preciso para ler os ficheiros de uma fonte. Nada disto fica no código.
/// </summary>
public record ConfigMapeamento
{
    /// <summary>"utf-8", "latin1" (ISO-8859-1) ou "windows-1252".</summary>
    public string Codificacao { get; init; } = "utf-8";
    public string Separador { get; init; } = ",";
    /// <summary>Separador decimal: "." ou ",".</summary>
    public string Decimal { get; init; } = ".";
    /// <summary>Linhas antes do cabeçalho (títulos, metadados).</summary>
    public int LinhasSaltar { get; init; }
    public LayoutTabela Layout { get; init; } = LayoutTabela.Longo;
    public ColunasMapeamento Colunas { get; init; } = new();
    /// <summary>Formato largo: modelo do nome da coluna de cada dia, com {dia} ou {dia:00} (ex.: "D{dia:00}", "{dia}").</summary>
    public string? ColunasDias { get; init; }
    /// <summary>JSON: propriedade com a lista de registos (ex.: "dados"); vazio se a raiz já é a lista.</summary>
    public string? CaminhoRegistos { get; init; }
    /// <summary>Formato .NET da data (ex.: "dd/MM/yyyy", "yyyy-MM-dd HH:mm"). Com hora, as leituras são sub-diárias.</summary>
    public string FormatoData { get; init; } = "yyyy-MM-dd";
    /// <summary>Formato da coluna de hora, se vier separada (ex.: "HH:mm").</summary>
    public string? FormatoHora { get; init; }
    /// <summary>Fuso IANA das horas do ficheiro (só conta em leituras com hora).</summary>
    public string FusoHorario { get; init; } = "Africa/Luanda";
    /// <summary>
    /// Hora local (0–23) em que começa o dia de observação. [A CONFIRMAR] com quem entrega: muitas estações lêem às 06h ou 09h.
    /// Só conta em leituras com hora; um valor diário com data usa <see cref="DataDoValor"/>.
    /// </summary>
    public int HoraInicioDia { get; init; }
    public DataDoValor DataDoValor { get; init; } = DataDoValor.InicioDoDia;
    [JsonConverter(typeof(UnidadeValorJsonConverter))]
    public UnidadeValor Unidade { get; init; } = UnidadeValor.Mm;
    /// <summary>Textos que significam "sem valor" (a célula vazia conta sempre). Comparação exacta e também numérica.</summary>
    public string[] CodigosEmFalta { get; init; } = [""];
    public Granularidade Granularidade { get; init; } = Granularidade.Diaria;
    public RegraAcumulacao Acumulacao { get; init; } = RegraAcumulacao.Soma;
    /// <summary>Prefixo da versão do conjunto; a versão gravada é "{prefixo}-m{versão do mapeamento}".</summary>
    public string VersaoConjunto { get; init; } = "entrega";
    public QualidadeObservacao Qualidade { get; init; } = QualidadeObservacao.Preliminar;
    /// <summary>Código da estação na fonte → local de observação.</summary>
    public Dictionary<string, EstacaoMapeada> Estacoes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // O conversor da unidade vem primeiro: os conversores das opções sobrepõem-se ao atributo do tipo.
        Converters = { new UnidadeValorJsonConverter(), new JsonStringEnumConverter(allowIntegerValues: false) },
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public string ParaJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Lê e valida. Erros por campo com códigos estáveis (MAPEAMENTO_INVALIDO).</summary>
    public static ConfigMapeamento Ler(string? json, FormatoMapeamento formato)
    {
        ConfigMapeamento? c;
        try { c = JsonSerializer.Deserialize<ConfigMapeamento>(string.IsNullOrWhiteSpace(json) ? "{}" : json, Json); }
        catch (JsonException e)
        {
            throw new ValidacaoException("MAPEAMENTO_INVALIDO", "configJson", $"ConfigJson inválida: {e.Message}");
        }
        c ??= new ConfigMapeamento();
        c = c with { Estacoes = new Dictionary<string, EstacaoMapeada>(c.Estacoes, StringComparer.OrdinalIgnoreCase) };
        var erros = c.Validar(formato);
        if (erros.Count > 0)
            throw new ValidacaoException("MAPEAMENTO_INVALIDO", "O mapeamento tem erros.", erros);
        return c;
    }

    public Dictionary<string, string[]> Validar(FormatoMapeamento formato)
    {
        var e = new Dictionary<string, string[]>();
        void Erro(string campo, string msg) => e[campo] = [$"MAPEAMENTO_INVALIDO: {msg}"];
        if (formato == FormatoMapeamento.Canonico) return e;

        if (Codificacao.ToLowerInvariant() is not ("utf-8" or "utf8" or "latin1" or "iso-8859-1" or "windows-1252"))
            Erro("codificacao", "Use utf-8, latin1 ou windows-1252.");
        if (formato == FormatoMapeamento.Csv && Separador is not ("," or ";" or "\t" or "|"))
            Erro("separador", "Use \",\", \";\", \"\\t\" ou \"|\".");
        if (Decimal is not ("." or ","))
            Erro("decimal", "Use \".\" ou \",\".");
        if (formato == FormatoMapeamento.Csv && Separador == "," && Decimal == ",")
            Erro("decimal", "Vírgula decimal com vírgula como separador é ambíguo: use \";\" como separador.");
        if (LinhasSaltar is < 0 or > 1000)
            Erro("linhasSaltar", "Entre 0 e 1000.");
        if (string.IsNullOrWhiteSpace(Colunas.Estacao) && Estacoes.Count != 1)
            Erro("colunas.estacao", "Indique a coluna da estação (ou uma só estação na tabela de estações).");
        if (Layout == LayoutTabela.Longo)
        {
            if (string.IsNullOrWhiteSpace(Colunas.Data)) Erro("colunas.data", "Indique a coluna da data.");
            if (string.IsNullOrWhiteSpace(Colunas.Valor)) Erro("colunas.valor", "Indique a coluna do valor.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(Colunas.Ano)) Erro("colunas.ano", "No formato largo, indique a coluna do ano.");
            if (string.IsNullOrWhiteSpace(Colunas.Mes)) Erro("colunas.mes", "No formato largo, indique a coluna do mês.");
            if (string.IsNullOrWhiteSpace(ColunasDias) || !ColunasDias.Contains("{dia"))
                Erro("colunasDias", "No formato largo, indique o modelo das colunas dos dias com {dia} ou {dia:00} (ex.: \"D{dia:00}\").");
            if (Granularidade != Granularidade.Diaria) Erro("granularidade", "O formato largo tem um valor por dia: use Diaria.");
            if (Unidade == UnidadeValor.AcumuladoDesde00h) Erro("unidade", "acumulado_desde_00h precisa de leituras com hora (formato longo).");
        }
        if (string.IsNullOrWhiteSpace(FormatoData)) Erro("formatoData", "Indique o formato da data (ex.: dd/MM/yyyy).");
        if (HoraInicioDia is < 0 or > 23) Erro("horaInicioDia", "Entre 0 e 23 (hora local).");
        if (!Enum.IsDefined(Granularidade)) Erro("granularidade", "Granularidade desconhecida.");
        if (Unidade == UnidadeValor.AcumuladoDesde00h && !TemHora)
            Erro("unidade", "acumulado_desde_00h precisa de hora na data (formatoData com HH) ou de uma coluna de hora.");
        if (TemHora && Granularidade != Granularidade.Diaria)
            Erro("granularidade", "Leituras com hora juntam-se por dia de observação: use Diaria.");
        if (Acumulacao == RegraAcumulacao.Nenhuma && Unidade == UnidadeValor.AcumuladoDesde00h)
            Erro("acumulacao", "A desacumulação soma incrementos: use Soma.");
        try { _ = Fuso(); }
        catch (Exception) { Erro("fusoHorario", $"Fuso desconhecido: \"{FusoHorario}\" (use um nome IANA, ex.: Africa/Luanda)."); }
        if (string.IsNullOrWhiteSpace(VersaoConjunto) || VersaoConjunto.Length > 40) Erro("versaoConjunto", "Entre 1 e 40 caracteres.");
        if (Qualidade == QualidadeObservacao.EmFalta || !Enum.IsDefined(Qualidade))
            Erro("qualidade", "Qualidade dos valores com número: Actualizado, Preliminar ou Atrasado (EmFalta é automático quando não há valor).");
        foreach (var (codigo, est) in Estacoes)
        {
            if (est.Latitude is < -90 or > 90 || est.Longitude is < -180 or > 180)
                Erro($"estacoes.{codigo}", "Coordenadas fora do intervalo WGS84.");
            if (est.Provincia is { } p && !Enum.IsDefined(p)) Erro($"estacoes.{codigo}.provincia", "Província desconhecida.");
            if ((est.Codigo ?? codigo).Length > 80) Erro($"estacoes.{codigo}.codigo", "No máximo 80 caracteres.");
        }
        return e;
    }

    [JsonIgnore]
    public bool TemHora => !string.IsNullOrWhiteSpace(Colunas.Hora) || FormatoData.Contains('H') || FormatoData.Contains('h');

    public TimeZoneInfo Fuso() => TimeZoneInfo.FindSystemTimeZoneById(FusoHorario);
}

/// <summary>Lê e escreve <see cref="UnidadeValor"/> com os nomes do mapeamento (mm, mm_dia, polegadas, acumulado_desde_00h).</summary>
public sealed class UnidadeValorJsonConverter : JsonConverter<UnidadeValor>
{
    public static readonly IReadOnlyDictionary<UnidadeValor, string> Nomes = new Dictionary<UnidadeValor, string>
    {
        [UnidadeValor.Mm] = "mm",
        [UnidadeValor.MmDia] = "mm_dia",
        [UnidadeValor.Polegadas] = "polegadas",
        [UnidadeValor.AcumuladoDesde00h] = "acumulado_desde_00h"
    };

    public override UnidadeValor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texto = reader.GetString() ?? "";
        foreach (var (u, nome) in Nomes)
            if (texto.Equals(nome, StringComparison.OrdinalIgnoreCase) || texto.Equals(u.ToString(), StringComparison.OrdinalIgnoreCase))
                return u;
        throw new JsonException($"Unidade desconhecida: \"{texto}\". Use {string.Join(", ", Nomes.Values)}.");
    }

    public override void Write(Utf8JsonWriter writer, UnidadeValor value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Nomes[value]);
}

/// <summary>
/// Configuração ajustada a um só ficheiro, derivada do mapeamento (ex.: o preset confirmado pela inspecção, com a estação e a
/// província do ficheiro). Não cria versão nova do mapeamento: quem a pede regista-a no relatório do lote, e ela é
/// recalculável a partir do original e do mapeamento.
/// </summary>
public record AjusteLote(ConfigMapeamento Config);
