using System.Text.Json.Nodes;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Contratos;

/// <summary>Uma versão do contrato de observação: o esquema JSON e a conversão para o modelo normalizado.</summary>
public interface IContratoObservacao
{
    /// <summary>Nome estável (ex.: "observacao_v1").</summary>
    string Nome { get; }

    /// <summary>Valida o documento contra o esquema e converte-o. Erros por campo ("milimetros" → mensagens).</summary>
    (ObservacaoContrato? Observacao, IReadOnlyDictionary<string, string[]> Erros) Converter(DocumentoObservacao documento);
}

/// <summary>Contratos activos. Várias versões convivem: cada leitura diz em qual vem.</summary>
public interface IRegistoContratos
{
    IContratoObservacao Obter(string nome);
    IReadOnlyList<string> Nomes { get; }
}
