using System.Globalization;
using System.Text.Json.Nodes;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Enums;
using Json.Schema;

namespace CadeLabs.Application.Contratos;

/// <summary>
/// observacao_v1. O esquema é Backend/docs/contratos/observacao_v1.json (embutido no assembly), e cada documento é
/// validado contra ele antes de ser convertido. Uma mudança incompatível cria observacao_v2 numa classe nova.
/// </summary>
public class ContratoObservacaoV1 : IContratoObservacao
{
    public const string NomeContrato = "observacao_v1";
    public const string FormatoData = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    private static readonly Lazy<JsonSchema> Esquema = new(() => CarregarEsquema(NomeContrato));

    public string Nome => NomeContrato;

    private static readonly EvaluationOptions OpcoesRapidas = new() { OutputFormat = OutputFormat.Flag };

    /// <summary>Texto do esquema, tal como está em docs/contratos.</summary>
    public static string TextoEsquema(string nome)
    {
        using var stream = typeof(ContratoObservacaoV1).Assembly.GetManifestResourceStream($"Contratos.{nome}.json")
            ?? throw new InvalidOperationException($"Esquema Contratos.{nome}.json não está embutido no assembly.");
        using var leitor = new StreamReader(stream);
        return leitor.ReadToEnd();
    }

    private static JsonSchema CarregarEsquema(string nome) => JsonSchema.FromText(TextoEsquema(nome));

    public (ObservacaoContrato? Observacao, IReadOnlyDictionary<string, string[]> Erros) Converter(DocumentoObservacao documento)
    {
        var erros = new Dictionary<string, List<string>>();
        void Erro(string campo, string codigo, string mensagem)
        {
            var chave = $"{documento.Origem}: {campo}";
            if (!erros.TryGetValue(chave, out var l)) erros[chave] = l = [];
            l.Add($"{codigo}: {mensagem}");
        }
        IReadOnlyDictionary<string, string[]> Fim() => erros.ToDictionary(e => e.Key, e => e.Value.ToArray());

        // F4: primeiro a verificação rápida e conservadora, depois o esquema (sim/não); a lista de erros só para os documentos inválidos.
        var valido = ValidacaoRapidaObservacaoV1.Valido(documento.Documento) || Esquema.Value.Evaluate(documento.Documento, OpcoesRapidas).IsValid;
        var resultado = valido ? null : Esquema.Value.Evaluate(documento.Documento, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (resultado is not null && !resultado.IsValid)
        {
            foreach (var d in resultado.Details.Where(d => d.Errors is { Count: > 0 }))
            {
                var campo = d.InstanceLocation.ToString().TrimStart('/').Replace('/', '.');
                foreach (var (palavra, mensagem) in d.Errors!)
                    Erro(campo.Length == 0 ? "documento" : campo, "ESQUEMA_INVALIDO", $"{palavra}: {mensagem}");
            }
            if (erros.Count == 0) Erro("documento", "ESQUEMA_INVALIDO", "O documento não cumpre o esquema observacao_v1.");
            return (null, Fim());
        }

        var d0 = documento.Documento;
        var inicio = Data(d0["inicio"]!.GetValue<string>());
        var fim = Data(d0["fim"]!.GetValue<string>());
        if (inicio is null) Erro("inicio", "DATA_INVALIDA", $"Data inexistente: {d0["inicio"]}.");
        if (fim is null) Erro("fim", "DATA_INVALIDA", $"Data inexistente: {d0["fim"]}.");
        if (erros.Count > 0) return (null, Fim());

        var local = d0["local"]!.AsObject();
        var obs = new ObservacaoContrato(
            NomeContrato,
            d0["fonte"]!.GetValue<string>().Trim(),
            d0["versaoConjunto"]!.GetValue<string>().Trim(),
            new LocalContrato(
                Enum.Parse<TipoLocalObservacao>(local["tipo"]!.GetValue<string>()),
                local["codigo"]!.GetValue<string>().Trim(),
                Numero<double>(local["latitude"]!),
                Numero<double>(local["longitude"]!),
                local["altitude"] is { } alt ? Numero<double>(alt) : null),
            inicio!.Value,
            fim!.Value,
            Enum.Parse<Granularidade>(d0["granularidade"]!.GetValue<string>()),
            d0["milimetros"] is { } mm ? Numero<decimal>(mm) : null,
            Enum.Parse<QualidadeObservacao>(d0["qualidade"]!.GetValue<string>()),
            d0["hashBruto"]!.GetValue<string>(),
            documento.Origem)
        {
            ValorBruto = Texto(d0["valorBruto"]),
            UnidadeOriginal = Texto(d0["unidadeOriginal"]),
            CodigoFalta = Texto(d0["codigoFalta"]),
            LinhaOrigem = Texto(d0["linhaOrigem"]),
            OrigemDados = Texto(d0["origemDados"])
        };
        return (obs, Fim());
    }

    private static string? Texto(JsonNode? n) => n is null ? null : n.GetValue<string>();

    private static DateTime? Data(string texto) =>
        DateTime.TryParseExact(texto, FormatoData, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d) ? d : null;

    /// <summary>Instante UTC no formato do contrato.</summary>
    public static string Formatar(DateTime utc) => utc.ToString(FormatoData, CultureInfo.InvariantCulture);

    /// <summary>
    /// Lê um número do documento já validado, venha ele de texto JSON ou de um adaptador que o criou como decimal
    /// ou double: passa pela forma JSON, sem perder casas (o decimal nunca passa por double).
    /// </summary>
    private static T Numero<T>(JsonNode n) where T : System.Numerics.INumber<T> =>
        T.Parse(n.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);
}
