using System.Globalization;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Adapters;

/// <summary>
/// Lê um CSV no contrato observacao_v1: cabeçalho fonte,local,inicio,fim,mm,versao (separador "," ou ";", ponto decimal).
/// Célula mm vazia ou com um código de <see cref="OpcoesObservacoes.CodigosEmFalta"/> = em falta (nulo, nunca zero).
/// Só lê e valida o formato; fontes, locais e duplicados são validados pelo serviço de ingestão.
/// </summary>
public class ImportadorFicheiroAdapter(string conteudo, OpcoesObservacoes opcoes) : IFonteClimaticaAdapter
{
    public static readonly string[] Colunas = ["fonte", "local", "inicio", "fim", "mm", "versao"];

    private LeituraObservacoes? _leitura;

    public LeituraObservacoes Ler() => _leitura ??= LerInterno();

    public Task<IReadOnlyList<ObservacaoV1>> ObterObservacoesAsync(LocalObservacao local, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoV1>>(Ler().Observacoes
            .Where(o => string.Equals(o.Local, local.Codigo, StringComparison.OrdinalIgnoreCase) && o.Inicio >= inicio && o.Fim <= fim)
            .ToList());

    private LeituraObservacoes LerInterno()
    {
        var erros = new Dictionary<string, List<string>>();
        void Erro(string campo, string codigo, string mensagem)
        {
            if (!erros.TryGetValue(campo, out var l)) erros[campo] = l = [];
            l.Add($"{codigo}: {mensagem}");
        }
        LeituraObservacoes Fim(List<ObservacaoV1> obs) =>
            new(obs, erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));

        var observacoes = new List<ObservacaoV1>();
        var linhas = conteudo.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if (string.IsNullOrWhiteSpace(conteudo) || linhas.Length == 0)
        {
            Erro("ficheiro", "FICHEIRO_VAZIO", "O ficheiro está vazio.");
            return Fim(observacoes);
        }

        var sep = linhas[0].Contains(';') ? ';' : ',';
        var cabecalho = linhas[0].Trim().TrimStart('﻿').Split(sep).Select(c => c.Trim().Trim('"').ToLowerInvariant()).ToArray();
        var faltam = Colunas.Where(c => !cabecalho.Contains(c)).ToList();
        if (faltam.Count > 0)
        {
            Erro("cabecalho", "COLUNAS_EM_FALTA", $"Faltam colunas: {string.Join(", ", faltam)}. Cabeçalho esperado: {string.Join(",", Colunas)}.");
            return Fim(observacoes);
        }
        if (linhas.Length - 1 > opcoes.MaxLinhasPorFicheiro)
        {
            Erro("ficheiro", "FICHEIRO_GRANDE_DEMAIS", $"No máximo {opcoes.MaxLinhasPorFicheiro} linhas por ficheiro.");
            return Fim(observacoes);
        }
        int Col(string nome) => Array.IndexOf(cabecalho, nome);

        for (var i = 1; i < linhas.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(linhas[i]) || linhas[i].TrimStart().StartsWith('#')) continue;
            var n = i + 1;
            var c = linhas[i].Split(sep).Select(x => x.Trim().Trim('"').Trim()).ToArray();
            if (c.Length < cabecalho.Length)
            {
                Erro($"linha {n}", "COLUNAS_EM_FALTA", $"Esperava {cabecalho.Length} colunas, tem {c.Length}.");
                continue;
            }

            var fonte = c[Col("fonte")];
            var local = c[Col("local")];
            var versao = c[Col("versao")];
            var ok = true;
            if (fonte.Length is 0 or > 40) { Erro($"linha {n}: fonte", "FONTE_INVALIDA", "Fonte vazia ou com mais de 40 caracteres."); ok = false; }
            if (local.Length is 0 or > 80) { Erro($"linha {n}: local", "LOCAL_INVALIDO", "Local vazio ou com mais de 80 caracteres."); ok = false; }
            if (versao.Length is 0 or > 40) { Erro($"linha {n}: versao", "VERSAO_INVALIDA", "Versão vazia ou com mais de 40 caracteres."); ok = false; }

            var inicio = LerData(c[Col("inicio")]);
            var fim = LerData(c[Col("fim")]);
            if (inicio is null) { Erro($"linha {n}: inicio", "DATA_INVALIDA", $"Data inválida \"{c[Col("inicio")]}\" (formato {string.Join(" ou ", opcoes.FormatosData)})."); ok = false; }
            if (fim is null) { Erro($"linha {n}: fim", "DATA_INVALIDA", $"Data inválida \"{c[Col("fim")]}\" (formato {string.Join(" ou ", opcoes.FormatosData)})."); ok = false; }

            var mmTexto = c[Col("mm")];
            decimal? mm = null;
            if (!EmFalta(mmTexto))
            {
                if (!decimal.TryParse(mmTexto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
                { Erro($"linha {n}: mm", "MM_INVALIDO", $"Valor \"{mmTexto}\" não é um número (use ponto decimal: 12.5)."); ok = false; }
                else mm = valor;
            }

            if (ok) observacoes.Add(new ObservacaoV1(fonte, versao, local, inicio!.Value, fim!.Value, mm, n));
        }

        if (observacoes.Count == 0 && erros.Count == 0)
            Erro("ficheiro", "FICHEIRO_VAZIO", "O ficheiro não tem linhas de dados.");
        return Fim(observacoes);
    }

    private bool EmFalta(string texto) =>
        texto.Length == 0 || opcoes.CodigosEmFalta.Any(c => string.Equals(c.Trim(), texto, StringComparison.OrdinalIgnoreCase));

    private DateOnly? LerData(string texto) =>
        DateOnly.TryParseExact(texto, opcoes.FormatosData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
