using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Regras;

/// <summary>Formato da referência legível por tipo: prefixo, se leva o ano e o número mínimo de dígitos.</summary>
public sealed record FormatoReferencia(string Tipo, string Prefixo, bool ComAno, int Digitos)
{
    public static readonly FormatoReferencia Proposta = new(nameof(Entities.Proposta), "PROP", true, 4);
    public static readonly FormatoReferencia Apolice = new(nameof(Entities.Apolice), "AGP", true, 5);
    public static readonly FormatoReferencia Evento = new(nameof(EventoSinistro), "EVT", false, 3);
    public static readonly FormatoReferencia Caso = new(nameof(Entities.Caso), "PR", false, 4);
    public static readonly FormatoReferencia Pagamento = new(nameof(PagamentoIndemnizacao), "PAY", false, 3);
    public static readonly FormatoReferencia Missao = new(nameof(Entities.Missao), "MS", false, 3);
    /// <summary>Referência de pagamento do prémio (9 dígitos, simulada): não é legível ao Cliente como as outras, é a que se paga.</summary>
    public static readonly FormatoReferencia PagamentoPremio = new("ReferenciaPagamentoPremio", "", false, 9);

    public static readonly IReadOnlyList<FormatoReferencia> Legiveis = [Proposta, Apolice, Evento, Caso, Pagamento, Missao];

    public static FormatoReferencia? DoTipo(Type tipo) => tipo.Name switch
    {
        nameof(Entities.Proposta) => Proposta,
        nameof(Entities.Apolice) => Apolice,
        nameof(EventoSinistro) => Evento,
        nameof(Entities.Caso) => Caso,
        nameof(PagamentoIndemnizacao) => Pagamento,
        nameof(Entities.Missao) => Missao,
        _ => null
    };

    /// <summary>Ano da chave do contador: o da criação nos tipos com ano; 0 nos outros (contador único, para a referência ser única).</summary>
    public int AnoChave(DateTime criadoEm) => ComAno ? criadoEm.Year : 0;

    public string Formatar(int ano, long numero)
    {
        var n = numero.ToString().PadLeft(Digitos, '0');
        if (Prefixo.Length == 0) return n;
        return ComAno ? $"{Prefixo}-{ano}-{n}" : $"{Prefixo}-{n}";
    }

    /// <summary>9 dígitos a começar por 5: 500000001, 500000002… (simulado; único pelo contador).</summary>
    public static string ReferenciaPagamentoPremio(long numero) => (500_000_000L + numero % 500_000_000L).ToString();

    /// <summary>O tipo de uma referência pelo prefixo (PROP, AGP, EVT, PR, PAY, MS); null se não reconhecer.</summary>
    public static FormatoReferencia? PeloPrefixo(string? referencia)
    {
        var r = referencia?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(r)) return null;
        var prefixo = r.Split('-')[0];
        return Legiveis.FirstOrDefault(f => f.Prefixo == prefixo);
    }
}
