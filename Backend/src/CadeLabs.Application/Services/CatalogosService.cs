using System.ComponentModel;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Services;

/// <summary>
/// Catálogos para o front (fecho T7): todos os enums públicos do domínio, sem base de dados (só reflexão), por isso a resposta é
/// sempre igual para a mesma versão do código e cacheável (ETag = hash do conteúdo).
/// </summary>
public static class CatalogosService
{
    private static readonly Lazy<(CatalogosResponse Resposta, string ETag)> Cache = new(Construir);

    public static CatalogosResponse Catalogos => Cache.Value.Resposta;
    public static string ETag => Cache.Value.ETag;

    /// <summary>Cores por nome do valor (estados). O front traduz o token na sua paleta; o backend não tem cores.</summary>
    private static readonly Dictionary<string, string> Cores = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Activa"] = "sucesso", ["Activo"] = "sucesso", ["Aprovado"] = "sucesso", ["Pago"] = "sucesso", ["Paga"] = "sucesso",
        ["Emitida"] = "sucesso", ["Concluida"] = "sucesso", ["Concluido"] = "sucesso", ["Confirmado"] = "sucesso",
        ["Validado"] = "sucesso", ["Homologada"] = "sucesso", ["Homologado"] = "sucesso", ["Oficial"] = "sucesso", ["Calibrado"] = "sucesso",
        ["ProntaAEmitir"] = "info", ["EmCurso"] = "info", ["EmAnalise"] = "info", ["Avaliacao"] = "info", ["Atribuida"] = "info",
        ["Aceite"] = "info", ["Cotada"] = "info", ["Decidido"] = "info",
        ["EmRevisao"] = "aviso", ["PremioPendente"] = "aviso", ["AguardaPagamento"] = "aviso", ["AguardaInformacao"] = "aviso",
        ["PorValidar"] = "aviso", ["Provisorio"] = "aviso", ["Ilustrativo"] = "aviso", ["Suspeito"] = "aviso", ["Limitrofe"] = "aviso",
        ["Recusada"] = "erro", ["Rejeitado"] = "erro", ["Cancelada"] = "erro", ["Suspenso"] = "erro", ["Suspensa"] = "erro",
        ["Expirada"] = "erro", ["Bloqueado"] = "erro", ["Inactivo"] = "erro", ["Encerrada"] = "neutro", ["Desactivada"] = "neutro"
    };

    /// <summary>Descrições curtas dos estados que o front mostra mais. Os outros valores usam o rótulo.</summary>
    private static readonly Dictionary<string, string> Descricoes = new()
    {
        ["EstadoProposta.Cotada"] = "Preço calculado e fixado até expirar.",
        ["EstadoProposta.Aceite"] = "O agricultor aceitou as condições; falta pagar.",
        ["EstadoProposta.PremioPendente"] = "Pagamento pedido, à espera de confirmação.",
        ["EstadoProposta.ProntaAEmitir"] = "Prémio confirmado; a apólice pode ser emitida.",
        ["EstadoProposta.Emitida"] = "Já deu origem a uma apólice.",
        ["EstadoProposta.Expirada"] = "Passou o prazo: é preciso pedir nova proposta.",
        ["EstadoApolice.Activa"] = "Em vigor: a chuva está a ser acompanhada.",
        ["EstadoEventoSinistro.Avaliacao"] = "A chuva da janela ainda está a ser avaliada.",
        ["EstadoEventoSinistro.EmRevisao"] = "Precisa da decisão de um Operador.",
        ["EstadoEventoSinistro.Aprovado"] = "Indemnização aprovada; falta a ordem de pagamento.",
        ["EstadoEventoSinistro.Pago"] = "Pagamento recebido (simulação).",
        ["EstadoMissao.Atribuida"] = "Atribuída a um Inspector; ainda não começou.",
        ["EstadoMissao.EmCurso"] = "O Inspector está no terreno.",
        ["EstadoMissao.Concluida"] = "Relatório entregue (só informação).",
        ["EstadoMissao.Cancelada"] = "Cancelada por um Gestor ou Operador, com motivo.",
        ["EstadoCobertura.SemDados"] = "Sem estações nem grelha: não se vende.",
        ["EstadoCobertura.SoGrelha"] = "Só dados de satélite: resultado preliminar.",
        ["EstadoCobertura.EstacaoParcial"] = "Há uma estação validada com série suficiente.",
        ["EstadoCobertura.Calibrada"] = "Estação e calibração homologadas na região.",
        ["EstadoParametro.Ilustrativo"] = "Valor de exemplo, a substituir pela NOSSA.",
        ["EstadoParametro.Provisorio"] = "Valor de partida, a confirmar pela NOSSA.",
        ["EstadoParametro.Calibrado"] = "Saído do backtest, com método e período.",
        ["EstadoParametro.Oficial"] = "Valor oficial da NOSSA, com referência."
    };

    private static (CatalogosResponse, string) Construir()
    {
        var enums = typeof(PapelFonte).Assembly.GetExportedTypes().Where(t => t.IsEnum).OrderBy(t => t.Name, StringComparer.Ordinal);
        var catalogos = new SortedDictionary<string, IReadOnlyList<ItemCatalogoResponse>>(StringComparer.Ordinal);
        foreach (var e in enums)
        {
            var campos = e == typeof(Provincia)
                ? CatalogoProvincias.Suportadas.Select(p => e.GetField(p.ToString(), BindingFlags.Public | BindingFlags.Static)!).ToList()
                : e == typeof(Cultura)
                    ? CatalogoCulturas.Suportadas.Select(c => e.GetField(c.ToString(), BindingFlags.Public | BindingFlags.Static)!).ToList()
                    : e.GetFields(BindingFlags.Public | BindingFlags.Static).ToList();
            var itens = campos
                .Select(f => (Valor: (Enum)f.GetValue(null)!, Campo: f))
                .Where(x => Convert.ToInt64(x.Valor) != 0)
                .Select((x, i) =>
                {
                    var codigo = x.Valor.ToString();
                    var rotulo = x.Campo.GetCustomAttribute<DescriptionAttribute>()?.Description ?? codigo;
                    var cor = x.Valor is EstadoCobertura ec ? CoberturaCalculator.CorToken(ec) : Cores.GetValueOrDefault(codigo, "neutro");
                    return new ItemCatalogoResponse(codigo, rotulo, Descricoes.GetValueOrDefault($"{e.Name}.{codigo}", rotulo), cor, i + 1);
                }).ToList();
            catalogos[char.ToLowerInvariant(e.Name[0]) + e.Name[1..]] = itens;
        }
        var corpo = string.Join("|", catalogos.Select(c => c.Key + ":" + string.Join(",", c.Value.Select(v => $"{v.Codigo}/{v.Rotulo}/{v.Descricao}/{v.CorToken}/{v.Ordem}"))));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(corpo)))[..16].ToLowerInvariant();
        return (new CatalogosResponse(hash, catalogos), $"\"{hash}\"");
    }
}
