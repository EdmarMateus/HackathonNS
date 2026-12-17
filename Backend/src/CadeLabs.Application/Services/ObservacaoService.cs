using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Ingestão de observações. Não conhece nenhuma fonte nem formato: lê com o adaptador que o IAdapterFactory resolve,
/// valida cada documento contra o esquema do contrato (IRegistoContratos) e só depois aplica as regras e grava.
/// </summary>
public class ObservacaoService(
    IFonteDadosRepository fontes,
    IVersaoConjuntoDadosRepository versoes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IFicheiroRecebidoRepository ficheiros,
    IAdapterFactory adaptadores,
    IRegistoContratos contratos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesObservacoes opcoes,
    IUnitOfWork unitOfWork,
    IDadosQualidadeRepository? qualidade = null,
    Trabalhos.ITrabalhoService? trabalhos = null) : IObservacaoService
{
    public const string CodigoImportacaoInvalida = "IMPORTACAO_INVALIDA";
    public const int MaxDiasConsulta = 366;

    public async Task<IngestaoObservacoesResponse> ImportarAsync(string nomeFicheiro, byte[] conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "importar observações de chuva");
        var texto = Texto(conteudo);
        var leitura = await adaptadores.Criar(opcoes.AdaptadorImportacao).LerAsync(new PedidoLeitura(null, texto), ct);
        var lote = Validar(leitura);
        return await GravarAsync(nomeFicheiro, conteudo, leitura.Contrato, lote, ct);
    }

    public async Task<IngestaoObservacoesResponse> IngerirDaFonteAsync(Guid fonteId, Guid? localId, DateOnly? inicio, DateOnly? fim,
        string? nomeFicheiro, byte[]? conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "ingerir observações de uma fonte");
        var fonte = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        if (inicio is { } i && fim is { } f)
        {
            if (f < i) throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
            if (PeriodoObservacao.Dias(i, f) > MaxDiasConsulta)
                throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {MaxDiasConsulta} dias por pedido.");
        }
        LocalObservacao? local = null;
        if (localId is { } id)
            local = await locais.GetByIdAsync(id, ct) ?? throw new NotFoundException("Local de observação não encontrado.");

        var texto = conteudo is { Length: > 0 } ? Texto(conteudo) : null;
        var leitura = await adaptadores.Criar(fonte).LerAsync(new PedidoLeitura(fonte, texto, local, inicio, fim), ct);
        var lote = Validar(leitura);
        var outras = lote.Where(o => !o.Fonte.Equals(fonte.Codigo, StringComparison.OrdinalIgnoreCase)).ToList();
        if (outras.Count > 0)
            throw new ValidacaoException(CodigoImportacaoInvalida, "Há observações de outra fonte: nada foi gravado.",
                outras.Take(20).ToDictionary(o => $"{o.Origem}: fonte",
                    o => new[] { $"FONTE_DIFERENTE: esperava {fonte.Codigo}, veio {o.Fonte}." }));
        if (lote.Count == 0)
            throw new ValidacaoException("SEM_OBSERVACOES", "observacoes", $"O adaptador {fonte.TipoAdapter} não devolveu observações para este pedido.");

        // O bruto é o ficheiro recebido ou, num adaptador que vai buscar dados, o que ele devolveu (já no contrato).
        var bruto = conteudo is { Length: > 0 }
            ? conteudo
            : Encoding.UTF8.GetBytes(new JsonObject
            {
                ["contrato"] = leitura.Contrato,
                ["observacoes"] = new JsonArray(leitura.Documentos.Select(d => (JsonNode)d.Documento.DeepClone()).ToArray())
            }.ToJsonString());
        return await GravarAsync(nomeFicheiro ?? $"{fonte.Codigo}-{fonte.TipoAdapter}.json", bruto, leitura.Contrato, lote, ct);
    }

    private string Texto(byte[] conteudo)
    {
        if (conteudo.Length == 0)
            throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "O ficheiro está vazio.");
        if (conteudo.Length > opcoes.MaxBytesPorFicheiro)
            throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro tem mais de {opcoes.MaxBytesPorFicheiro} bytes.");
        try { return new UTF8Encoding(false, true).GetString(conteudo); }
        catch (DecoderFallbackException)
        { throw new ValidacaoException("CODIFICACAO_INVALIDA", "ficheiro", "O ficheiro não está em UTF-8."); }
    }

    /// <summary>Erros de formato do adaptador e esquema do contrato, documento a documento. Tudo ou nada.</summary>
    private IReadOnlyList<ObservacaoContrato> Validar(LeituraFonte leitura)
    {
        var erros = leitura.Erros.ToDictionary(e => e.Key, e => e.Value.ToList());
        var lote = new List<ObservacaoContrato>();
        if (leitura.Documentos.Count > 0)
        {
            var contrato = contratos.Obter(leitura.Contrato);
            foreach (var d in leitura.Documentos)
            {
                var (obs, e) = contrato.Converter(d);
                foreach (var (campo, mensagens) in e)
                {
                    if (!erros.TryGetValue(campo, out var l)) erros[campo] = l = [];
                    l.AddRange(mensagens);
                }
                if (obs is not null) lote.Add(obs);
            }
        }
        if (erros.Count > 0)
            throw new ValidacaoException(CodigoImportacaoInvalida, "O ficheiro tem erros: nada foi gravado.",
                erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));
        return lote;
    }

    private async Task<IngestaoObservacoesResponse> GravarAsync(string nomeFicheiro, byte[] bruto, string contrato,
        IReadOnlyList<ObservacaoContrato> lote, CancellationToken ct)
    {
        var hash = Convert.ToHexString(SHA256.HashData(bruto)).ToLowerInvariant();
        IngestaoObservacoesResponse resposta = null!;
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var ficheiroNovo = !await ficheiros.ExistsByHashAsync(hash, ct);
            if (ficheiroNovo)
            {
                var nome = string.IsNullOrWhiteSpace(nomeFicheiro) ? "observacoes" : nomeFicheiro.Trim();
                await ficheiros.AddAsync(new FicheiroRecebido
                {
                    Hash = hash,
                    Nome = nome[..Math.Min(nome.Length, 200)],
                    Contrato = contrato,
                    Conteudo = bruto,
                    TamanhoBytes = bruto.LongLength,
                    RecebidoEm = clock.AgoraUtc,
                    RecebidoPor = actor.Nome
                }, ct);
            }
            resposta = (await IngerirAsync(lote, hash, ct)) with { FicheiroNovo = ficheiroNovo };
        }, ct);
        return resposta;
    }

    public async Task<IngestaoObservacoesResponse> IngerirAsync(IReadOnlyList<ObservacaoContrato> lote, string hashOrigem, CancellationToken ct,
        OpcoesIngestao? opcoesIngestao = null)
    {
        var oi = opcoesIngestao ?? new OpcoesIngestao();
        if (lote.Count == 0)
            throw new ValidacaoException("SEM_OBSERVACOES", "observacoes", "Não há observações para ingerir.");
        if (string.IsNullOrWhiteSpace(hashOrigem))
            throw new ValidacaoException("HASH_EM_FALTA", "hashOrigem", "Cada observação tem de indicar o hash do ficheiro de origem.");

        var erros = new Dictionary<string, List<string>>();
        void Erro(ObservacaoContrato o, string campo, string codigo, string mensagem)
        {
            var chave = $"{o.Origem}: {campo}";
            if (!erros.TryGetValue(chave, out var lista)) erros[chave] = lista = [];
            lista.Add($"{codigo}: {mensagem}");
        }

        // 1. Validar tudo antes de gravar (tudo ou nada).
        var fontesPorCodigo = new Dictionary<string, FonteDados?>(StringComparer.OrdinalIgnoreCase);
        var locaisPorCodigo = new Dictionary<string, LocalObservacao?>(StringComparer.OrdinalIgnoreCase);
        var locaisNovos = new Dictionary<string, LocalObservacao>(StringComparer.OrdinalIgnoreCase);
        var validas = new List<(ObservacaoContrato O, FonteDados F, LocalObservacao L, Granularidade G)>();
        foreach (var o in lote)
        {
            if (!fontesPorCodigo.TryGetValue(o.Fonte, out var fonte))
                fontesPorCodigo[o.Fonte] = fonte = await fontes.GetByCodigoAsync(o.Fonte, ct);
            if (!locaisPorCodigo.TryGetValue(o.Local.Codigo, out var local))
                locaisPorCodigo[o.Local.Codigo] = local = await locais.GetByCodigoAsync(o.Local.Codigo, ct);

            var ok = true;
            if (fonte is null) { Erro(o, "fonte", "FONTE_DESCONHECIDA", $"Não há nenhuma fonte com o código \"{o.Fonte}\" (ver GET /api/v1/fontes)."); ok = false; }

            local ??= locaisNovos.GetValueOrDefault(o.Local.Codigo);
            void ErroLinha(string campo, string codigo, string mensagem) { Erro(o, campo, codigo, mensagem); ok = false; }
            local = RegrasIngestao.ResolverLocal(o, local, oi.ProvinciaPorLocal?.GetValueOrDefault(o.Local.Codigo), opcoes, ErroLinha, out var localNovo);
            if (localNovo) locaisNovos[o.Local.Codigo] = local!;
            var granularidade = RegrasIngestao.VerificarPeriodoEValor(o, fonte, opcoes, ErroLinha);

            if (ok) validas.Add((o, fonte!, local!, granularidade!.Value));
        }

        // Duplicados no próprio lote: a mesma chave com valores diferentes é ambígua.
        foreach (var grupo in validas.GroupBy(v => (v.F.Id, v.O.VersaoConjunto, Local: v.L.Codigo.ToUpperInvariant(), v.O.DataInicio, v.O.DataFim)).Where(g => g.Count() > 1))
            if (grupo.Select(v => v.O.Milimetros).Distinct().Count() > 1)
                foreach (var v in grupo.Skip(1))
                    Erro(v.O, "milimetros", "DUPLICADO_COM_VALOR_DIFERENTE", "O mesmo local e período aparece mais de uma vez com valores diferentes.");

        // 2. Comparar com o que já está gravado (mesma fonte, versão, local e período).
        var versoesPorChave = new Dictionary<(Guid, string), VersaoConjuntoDados?>();
        async Task<VersaoConjuntoDados?> Versao(Guid fonteId, string versao)
        {
            if (!versoesPorChave.TryGetValue((fonteId, versao), out var v))
                versoesPorChave[(fonteId, versao)] = v = await versoes.GetAsync(fonteId, versao, ct);
            return v;
        }

        var existentes = new Dictionary<(Guid VersaoId, Guid LocalId, DateOnly, DateOnly), ObservacaoPrecipitacao>();
        foreach (var porLocal in validas.Where(v => !locaisNovos.ContainsKey(v.L.Codigo)).GroupBy(v => v.L.Id))
        {
            var lista = await observacoes.ListAsync(porLocal.Key, porLocal.Min(v => v.O.DataInicio), porLocal.Max(v => v.O.DataFim), ct);
            foreach (var e in lista) existentes[(e.VersaoId, e.LocalObservacaoId, e.Inicio, e.Fim)] = e;
        }

        var aGravar = new List<(ObservacaoContrato O, FonteDados F, LocalObservacao L, Granularidade G)>();
        var emQuarentena = new List<(ObservacaoContrato O, FonteDados F, LocalObservacao L, ObservacaoPrecipitacao Gravada)>();
        var jaExistentes = 0;
        var chavesVistas = new HashSet<(Guid, string, string, DateOnly, DateOnly)>();
        foreach (var v in validas)
        {
            if (!chavesVistas.Add((v.F.Id, v.O.VersaoConjunto, v.L.Codigo.ToUpperInvariant(), v.O.DataInicio, v.O.DataFim))) { jaExistentes++; continue; }
            var versao = await Versao(v.F.Id, v.O.VersaoConjunto);
            if (versao is not null && existentes.TryGetValue((versao.Id, v.L.Id, v.O.DataInicio, v.O.DataFim), out var gravada))
            {
                if (gravada.Milimetros == v.O.Milimetros) { jaExistentes++; continue; }
                if (oi.ConflitosEmQuarentena && qualidade is not null)
                {
                    emQuarentena.Add((v.O, v.F, v.L, gravada));
                    continue;
                }
                Erro(v.O, "milimetros", "CONFLITO_MESMA_VERSAO",
                    $"Já existe um valor diferente para este local e período na versão {v.O.VersaoConjunto} ({Texto(gravada.Milimetros)}). " +
                    "Uma versão publicada não muda: uma correcção chega como versão nova.");
                continue;
            }
            aGravar.Add(v);
        }

        if (erros.Count > 0)
            throw new ValidacaoException(CodigoImportacaoInvalida, "Há observações inválidas: nada foi gravado.",
                erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));

        // 3. Gravar (ou, em seco, só dizer o que se gravaria).
        var criados = locaisNovos.Values.Where(l => aGravar.Any(v => ReferenceEquals(v.L, l))).ToList();
        if (oi.Seco)
            return new IngestaoObservacoesResponse(hashOrigem, false, lote.Count, aGravar.Count, jaExistentes,
                aGravar.Count(v => v.O.Milimetros is null),
                $"Em seco: {aGravar.Count} seriam gravadas, {jaExistentes} já existem; {criados.Count} locais novos. Nada foi escrito.",
                string.Join(", ", lote.Select(o => o.Contrato).Distinct()), criados.Count);
        foreach (var novo in criados)
        {
            // Estação virtual (ex.: "Calulo (Virtual Station)"): marcada, nunca apagada (fecho dos dados, D4).
            novo.Virtual = novo.Codigo.Contains("VIRTUAL", StringComparison.OrdinalIgnoreCase)
                           || lote.Any(o => o.Local.Codigo == novo.Codigo && (o.LinhaOrigem ?? "").Contains("virtual", StringComparison.OrdinalIgnoreCase));
            await locais.AddAsync(novo, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.CriarLocalObservacao, EntidadesAuditoria.LocalObservacao, novo.Id,
                $"Antes: não existia. Depois: {novo.Tipo} {novo.Codigo} em ({novo.Latitude}, {novo.Longitude}), altitude " +
                $"{(novo.Altitude is { } alt ? $"{alt} m" : "desconhecida")}, região {novo.Regiao?.GetDescription() ?? "por atribuir"} " +
                (novo.Provincia is { } pv ? $"(da província declarada, {pv.GetDescription()}). " : "(da capital de província mais próxima, a confirmar com o INAMET). ") +
                $"Estado: por validar. Criado pela ingestão do contrato{(oi.LoteImportacaoId is { } lid ? $" (lote {lid})" : "")}.", ct);
        }

        var agora = clock.AgoraUtc;
        var emFalta = 0;
        var novas = new List<ObservacaoPrecipitacao>(aGravar.Count);
        foreach (var v in aGravar)
        {
            var versao = await Versao(v.F.Id, v.O.VersaoConjunto);
            if (versao is null)
            {
                versao = new VersaoConjuntoDados { FonteDadosId = v.F.Id, Versao = v.O.VersaoConjunto, Estado = EstadoVersao.Preliminar };
                await versoes.AddAsync(versao, ct);
                versoesPorChave[(v.F.Id, v.O.VersaoConjunto)] = versao;
            }
            if (v.O.Milimetros is null) emFalta++;
            novas.Add(new ObservacaoPrecipitacao
            {
                FonteDadosId = v.F.Id,
                VersaoId = versao.Id,
                LocalObservacaoId = v.L.Id,
                Inicio = v.O.DataInicio,
                Fim = v.O.DataFim,
                Granularidade = v.G,
                Milimetros = v.O.Milimetros,
                Qualidade = v.O.Qualidade,
                IngeridaEm = agora,
                HashOrigem = hashOrigem,
                HashBruto = v.O.HashBruto,
                LoteImportacaoId = oi.LoteImportacaoId,
                ValorBruto = v.O.ValorBruto,
                UnidadeOriginal = v.O.UnidadeOriginal,
                CodigoFalta = v.O.Milimetros is null ? v.O.CodigoFalta : null,
                LinhaOrigem = v.O.LinhaOrigem ?? (v.O.Origem.Length <= 60 ? v.O.Origem : v.O.Origem[..60]),
                OrigemDados = OrigensObservacao.Normalizar(v.O.OrigemDados)
            });
        }

        // Quarentena (fecho dos dados, D3): os dois valores ficam guardados; o gravado continua a contar até o Gestor decidir.
        foreach (var (o, f, l, gravada) in emQuarentena)
        {
            if (await qualidade!.ExisteConflitoAsync(gravada.Id, hashOrigem, ct)) continue;
            await qualidade.AddConflitoAsync(new ConflitoObservacao
            {
                FonteDadosId = f.Id, LocalObservacaoId = l.Id, Inicio = o.DataInicio, Fim = o.DataFim, ObservacaoId = gravada.Id,
                MilimetrosGravado = gravada.Milimetros, MilimetrosNovo = o.Milimetros, VersaoNova = o.VersaoConjunto,
                HashOrigemNovo = hashOrigem, LinhaOrigemNovo = o.LinhaOrigem ?? o.Origem, LoteImportacaoId = oi.LoteImportacaoId
            }, ct);
        }
        if (emQuarentena.Count > 0)
            await auditoria.RegistarAsync(AccoesAuditoria.ConflitoObservacaoQuarentena, EntidadesAuditoria.Observacao, null,
                $"Antes: {emQuarentena.Count} observações já gravadas. Depois: o mesmo local e período chegou com outro valor no ficheiro sha256 " +
                $"{hashOrigem}; ficam em quarentena (os dois valores guardados) até o Gestor resolver. Exemplo: " +
                string.Join("; ", emQuarentena.Take(3).Select(q => $"{q.L.Codigo} {q.O.DataInicio:yyyy-MM-dd}: {Texto(q.Gravada.Milimetros)} vs {Texto(q.O.Milimetros)}")) + ".", ct);

        var contratosLidos = string.Join(", ", lote.Select(o => o.Contrato).Distinct());
        var mensagem = $"{lote.Count} lidas: {aGravar.Count} gravadas ({emFalta} em falta, sem valor), {jaExistentes} já existiam e foram ignoradas" +
                       (criados.Count > 0 ? $"; {criados.Count} locais novos." : ".");
        await auditoria.RegistarAsync(AccoesAuditoria.ImportarObservacoes, EntidadesAuditoria.Observacao, null,
            $"Ingestão {contratosLidos}, ficheiro sha256 {hashOrigem}{(oi.LoteImportacaoId is { } loteId ? $", lote {loteId}" : "")}. Antes: {jaExistentes} destas observações já gravadas. " +
            $"Depois: {aGravar.Count} novas ({emFalta} em falta). Fontes: {string.Join(", ", aGravar.Select(v => v.F.Codigo).Distinct())}.", ct);
        // Versões e locais novos primeiro (as observações apontam para eles); depois as observações de uma vez (COPY no PostgreSQL),
        // na mesma transacção.
        await unitOfWork.SaveChangesAsync(ct);
        await observacoes.AddRangeAsync(novas, ct);

        // Pipeline único (fecho dos dados, D2): qualidade → pêntadas → climatologia, em segundo plano e idempotente.
        if (trabalhos is not null && aGravar.Count > 0)
            foreach (var fonteId in aGravar.Select(v => v.F.Id).Distinct())
                await trabalhos.EnfileirarAsync(TipoTrabalho.AvaliarQualidade, new Trabalhos.EntradaRecalculo(fonteId, null),
                    $"qualidade:{fonteId:N}:{hashOrigem}", ct);
        return new IngestaoObservacoesResponse(hashOrigem, true, lote.Count, aGravar.Count, jaExistentes, emFalta, mensagem, contratosLidos, criados.Count)
            { EmQuarentena = emQuarentena.Count };
    }

    public async Task<IReadOnlyList<ObservacaoPrecipitacaoResponse>> ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (PeriodoObservacao.Dias(inicio, fim) > MaxDiasConsulta)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {MaxDiasConsulta} dias por consulta.");
        var local = await locais.GetByIdAsync(localId, ct) ?? throw new NotFoundException("Local de observação não encontrado.");

        var lista = await observacoes.ListAsync(local.Id, inicio, fim, ct);
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var porVersao = (await versoes.ListByIdsAsync(lista.Select(o => o.VersaoId).Distinct().ToList(), ct)).ToDictionary(v => v.Id);

        return lista.Select(o =>
        {
            var f = porFonte[o.FonteDadosId];
            var v = porVersao[o.VersaoId];
            return new ObservacaoPrecipitacaoResponse(o.Id, f.Codigo, f.Nome, v.Versao, v.Estado, local.Codigo, o.Inicio, o.Fim,
                o.Granularidade, o.Milimetros, o.MilimetrosCalibrados, o.Qualidade, o.IngeridaEm, o.HashOrigem, o.HashBruto, Explicar(o, f, v));
        }).ToList();
    }

    private static string Texto(decimal? mm) => mm is { } v ? v.ToMm() : "em falta";

    private static string Explicar(ObservacaoPrecipitacao o, FonteDados f, VersaoConjuntoDados v)
    {
        var periodo = o.Inicio == o.Fim ? $"em {o.Inicio.ToData()}" : $"de {o.Inicio.ToData()} a {o.Fim.ToData()}";
        var origem = $"{f.Nome}, versão {v.Versao} ({v.Estado.GetDescription().ToLowerInvariant()})";
        var calibrado = o.MilimetrosCalibrados is { } c ? $" Valor calibrado (homologado): {c.ToMm()}; o original não muda." : "";
        return o.Milimetros is { } mm
            ? $"Chuva acumulada {periodo}: {mm.ToMm()} ({origem}).{calibrado}"
            : $"Chuva acumulada {periodo}: sem valor, em falta na fonte ({origem}). Não é contada como zero.";
    }
}
