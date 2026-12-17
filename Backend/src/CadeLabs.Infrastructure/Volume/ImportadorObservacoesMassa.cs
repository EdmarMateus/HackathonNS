using System.Diagnostics;
using System.Text;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Services;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Application.Volume;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;

namespace CadeLabs.Infrastructure.Volume;

/// <summary>
/// Importação em massa do CSV canónico observacao_v1 (um CSV ou um zip de CSV). Por ficheiro, numa transacção:
/// leitura em streaming com as regras de RegrasIngestao → COPY binário para uma tabela temporária → verificação de
/// duplicados e conflitos em SQL → INSERT … ON CONFLICT DO NOTHING. Tudo ou nada por ficheiro; repetir não duplica.
/// Fora do Postgres (testes InMemory) usa a ingestão normal, com as mesmas regras.
/// </summary>
public class ImportadorObservacoesMassa(AppDbContext context, IArmazenamentoFicheiros armazenamento, IObservacaoService observacoes,
    IAuditoriaService auditoria, OpcoesObservacoes opcoesObs, OpcoesUploads opcoesUploads, IClock clock, IVersoesRecursos versoesRecursos) : IImportadorObservacoesMassa
{
    public const string Metodo =
        "CSV canónico observacao_v1 lido em streaming; COPY binário para staging e INSERT … ON CONFLICT DO NOTHING, uma transacção por ficheiro " +
        "(com erros, nada desse ficheiro é gravado). Mesmo valor já gravado: ignorado. Valor diferente na mesma versão: conflito.";
    private const int MaxExemplos = 20;
    private const int ReportarCada = 20_000;

    public async Task<ResultadoImportacaoMassa> ImportarAsync(string hashFicheiro, string nomeFicheiro, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var info = await armazenamento.ObterAsync(hashFicheiro, ct) ?? throw new NotFoundException("Ficheiro não encontrado.");
        await using var s = await armazenamento.AbrirAsync(hashFicheiro, ct);
        var resultados = new List<ResultadoFicheiroMassa>();
        var fontes = new HashSet<Guid>();

        if (info.Tipo == TipoConteudo.Zip)
        {
            var feitos = 0;
            await VerificacaoUpload.PercorrerZipAsync(s, opcoesUploads, async (entrada, stream) =>
            {
                feitos++;
                if (entrada.Tipo != TipoConteudo.Csv)
                {
                    resultados.Add(new ResultadoFicheiroMassa(entrada.Nome, 0, 0, 0, 0, 0, 1,
                        [$"ficheiro: TIPO_NAO_ACEITE: o conteúdo parece {VerificacaoUpload.Nome(entrada.Tipo)}; dentro do zip só CSV canónico."], 0));
                    return;
                }
                await progresso.ReportarAsync(0, $"Ficheiro {feitos} do zip: {entrada.Nome}.", ct);
                var r = await ImportarCsvAsync(stream, entrada.Nome, hashFicheiro, null, progresso, fontes, ct);
                resultados.Add(r);
                await progresso.ReportarAsync(0, $"{entrada.Nome}: {r.Gravadas} gravadas, {r.JaExistentes} já existiam, {r.TotalErros} erros.", ct);
            }, ct);
        }
        else if (info.Tipo == TipoConteudo.Csv)
            resultados.Add(await ImportarCsvAsync(s, info.Nome, hashFicheiro, info.TamanhoBytes, progresso, fontes, ct));
        else
            throw new ValidacaoException("TIPO_NAO_ACEITE", "ficheiro", $"O conteúdo parece {VerificacaoUpload.Nome(info.Tipo)}; aceita-se CSV ou zip de CSV.");

        return new ResultadoImportacaoMassa(hashFicheiro, resultados, fontes.ToList(), Metodo);
    }

    private async Task<ResultadoFicheiroMassa> ImportarCsvAsync(Stream conteudo, string nome, string hashFicheiro, long? tamanho,
        IProgressoTrabalho progresso, HashSet<Guid> fontesAfectadas, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        await using var contado = new StreamContado(conteudo, _ => { });
        using var leitor = new StreamReader(contado, new UTF8Encoding(false, throwOnInvalidBytes: false), detectEncodingFromByteOrderMarks: true, 65536);
        var r = context.Database.IsNpgsql()
            ? await CopyAsync(leitor, nome, hashFicheiro, tamanho, contado, progresso, fontesAfectadas, ct)
            : await EmMemoriaAsync(leitor, nome, hashFicheiro, fontesAfectadas, ct);
        context.ChangeTracker.Clear();
        return r with { Milissegundos = sw.ElapsedMilliseconds };
    }

    // ---------------- Postgres: COPY binário + ON CONFLICT ----------------

    private async Task<ResultadoFicheiroMassa> CopyAsync(StreamReader leitor, string nome, string hashFicheiro, long? tamanho, StreamContado contado,
        IProgressoTrabalho progresso, HashSet<Guid> fontesAfectadas, CancellationToken ct)
    {
        var fontes = await context.FontesDados.AsNoTracking().ToDictionaryAsync(f => f.Codigo.ToUpperInvariant(), ct);
        var locais = (await context.LocaisObservacao.AsNoTracking().ToListAsync(ct)).ToDictionary(l => l.Codigo.ToUpperInvariant());
        var versoes = (await context.VersoesConjuntoDados.AsNoTracking().ToListAsync(ct)).ToDictionary(v => (v.FonteDadosId, v.Versao));
        var locaisNovos = new Dictionary<string, LocalObservacao>();
        var versoesNovas = new Dictionary<(Guid, string), VersaoConjuntoDados>();
        var erros = new List<string>();
        var totalErros = 0;
        var lidas = 0;
        var fontesFicheiro = new HashSet<Guid>();
        void Erro(int linha, string campo, string codigoMensagem)
        {
            totalErros++;
            if (erros.Count < MaxExemplos) erros.Add($"linha {linha}: {campo}: {codigoMensagem}");
        }

        await using var tx = await context.Database.BeginTransactionAsync(ct);
        var conn = (NpgsqlConnection)context.Database.GetDbConnection();
        var npgTx = (NpgsqlTransaction)tx.GetDbTransaction();
        await Executar(conn, npgTx, """
            CREATE TEMP TABLE stg_observacoes (linha int NOT NULL, fonte uuid NOT NULL, versao uuid NOT NULL, local uuid NOT NULL,
              inicio date NOT NULL, fim date NOT NULL, gran text NOT NULL, mm numeric(12,4), qual text NOT NULL, hash_bruto text NOT NULL)
            ON COMMIT DROP
            """, ct);

        await using (var copy = await conn.BeginBinaryImportAsync(
                         "COPY stg_observacoes (linha, fonte, versao, local, inicio, fim, gran, mm, qual, hash_bruto) FROM STDIN (FORMAT BINARY)", ct))
        {
            await foreach (var linha in LeitorCanonicoStreaming.LerAsync(leitor, opcoesObs.CodigosEmFalta, ct))
            {
                if (linha.Observacao is null)
                {
                    if (linha.Erros.Any(e => e.Campo is "cabecalho" or "ficheiro")) { foreach (var e in linha.Erros) Erro(linha.Numero, e.Campo, e.Mensagem); break; }
                    lidas++;
                    foreach (var e in linha.Erros) Erro(linha.Numero, e.Campo, e.Mensagem);
                    continue;
                }
                lidas++;
                var o = linha.Observacao;
                var ok = true;
                void ErroRegra(string campo, string codigo, string mensagem) { Erro(linha.Numero, campo, $"{codigo}: {mensagem}"); ok = false; }
                if (!fontes.TryGetValue(o.Fonte.ToUpperInvariant(), out var fonte))
                    ErroRegra("fonte", "FONTE_DESCONHECIDA", $"Não há nenhuma fonte com o código \"{o.Fonte}\" (ver GET /api/v1/fontes).");
                var chaveLocal = o.Local.Codigo.ToUpperInvariant();
                var existente = locais.GetValueOrDefault(chaveLocal) ?? locaisNovos.GetValueOrDefault(chaveLocal);
                var local = RegrasIngestao.ResolverLocal(o, existente, null, opcoesObs, ErroRegra, out var novo);
                if (novo) locaisNovos[chaveLocal] = local!;
                var granularidade = RegrasIngestao.VerificarPeriodoEValor(o, fonte, opcoesObs, ErroRegra);
                if (!ok || fonte is null || local is null || granularidade is null) continue;

                if (!versoes.TryGetValue((fonte.Id, o.VersaoConjunto), out var versao) && !versoesNovas.TryGetValue((fonte.Id, o.VersaoConjunto), out versao))
                    versoesNovas[(fonte.Id, o.VersaoConjunto)] = versao = new VersaoConjuntoDados
                        { FonteDadosId = fonte.Id, Versao = o.VersaoConjunto, Estado = EstadoVersao.Preliminar };
                fontesFicheiro.Add(fonte.Id);

                if (totalErros > 0) continue; // já não se grava nada deste ficheiro: só se continua a validar
                await copy.StartRowAsync(ct);
                await copy.WriteAsync(linha.Numero, NpgsqlDbType.Integer, ct);
                await copy.WriteAsync(fonte.Id, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(versao.Id, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(local.Id, NpgsqlDbType.Uuid, ct);
                await copy.WriteAsync(o.DataInicio, NpgsqlDbType.Date, ct);
                await copy.WriteAsync(o.DataFim, NpgsqlDbType.Date, ct);
                await copy.WriteAsync(granularidade.Value.ToString(), NpgsqlDbType.Text, ct);
                if (o.Milimetros is { } mm) await copy.WriteAsync(mm, NpgsqlDbType.Numeric, ct);
                else await copy.WriteNullAsync(ct);
                await copy.WriteAsync(o.Qualidade.ToString(), NpgsqlDbType.Text, ct);
                await copy.WriteAsync(o.HashBruto, NpgsqlDbType.Text, ct);

                if (lidas % ReportarCada == 0)
                    await progresso.ReportarAsync(tamanho is > 0 ? (int)(contado.Lidos * 90 / tamanho.Value) : 0,
                        $"{nome}: {lidas} linhas lidas.", ct);
            }
            if (lidas == 0 && totalErros == 0) Erro(1, "ficheiro", "FICHEIRO_VAZIO: O ficheiro não tem linhas de dados.");
            if (totalErros > 0) return Falhou(); // sem Complete: o COPY é cancelado e a transacção desfeita
            await copy.CompleteAsync(ct);
        }

        // Novos locais e versões primeiro (as observações apontam para eles), na mesma transacção.
        if (locaisNovos.Count > 0 || versoesNovas.Count > 0)
        {
            await context.LocaisObservacao.AddRangeAsync(locaisNovos.Values, ct);
            await context.VersoesConjuntoDados.AddRangeAsync(versoesNovas.Values, ct);
            foreach (var l in locaisNovos.Values)
                await auditoria.RegistarSistemaAsync(AccoesAuditoria.CriarLocalObservacao, EntidadesAuditoria.LocalObservacao, l.Id,
                    $"Antes: não existia. Depois: {l.Tipo} {l.Codigo} em ({l.Latitude}, {l.Longitude}), altitude " +
                    $"{(l.Altitude is { } alt ? $"{alt} m" : "desconhecida")}, região {l.Regiao?.GetDescription() ?? "por atribuir"} " +
                    $"(da capital de província mais próxima, a confirmar com o INAMET). Estado: por validar. Criado pela importação em massa de {nome} (sha256 {hashFicheiro}).", ct);
            await context.SaveChangesAsync(ct);
        }
        await Executar(conn, npgTx, "ANALYZE stg_observacoes", ct);

        // Duplicados com valores diferentes dentro do ficheiro.
        await using (var cmd = new NpgsqlCommand("""
            SELECT min(linha), max(linha) FROM stg_observacoes GROUP BY fonte, versao, local, inicio, fim
            HAVING count(DISTINCT mm) + max(CASE WHEN mm IS NULL THEN 1 ELSE 0 END) > 1 ORDER BY 1
            """, conn, npgTx) { CommandTimeout = TempoLimiteComandoSegundos })
        await using (var rd = await cmd.ExecuteReaderAsync(ct))
            while (await rd.ReadAsync(ct))
                Erro(rd.GetInt32(1), "milimetros", $"DUPLICADO_COM_VALOR_DIFERENTE: O mesmo local e período aparece mais de uma vez com valores diferentes (também na linha {rd.GetInt32(0)}).");

        // Conflitos com o que já está gravado na mesma versão. Fecho dos dados (D5): procura por linha no índice único
        // (CROSS JOIN LATERAL … LIMIT 1); o JOIN anterior juntava só por VersaoId (n × n) e passava o tempo limite na retoma.
        await using (var cmd = new NpgsqlCommand("""
            SELECT s.linha, o."Milimetros", v."Versao" FROM stg_observacoes s
            CROSS JOIN LATERAL (SELECT p."Milimetros" FROM observacoes_precipitacao p
                 WHERE p."FonteDadosId" = s.fonte AND p."VersaoId" = s.versao AND p."LocalObservacaoId" = s.local
                   AND p."Inicio" = s.inicio AND p."Fim" = s.fim LIMIT 1) o
            JOIN versoes_conjunto_dados v ON v."Id" = s.versao
            WHERE o."Milimetros" IS DISTINCT FROM s.mm ORDER BY s.linha
            """, conn, npgTx) { CommandTimeout = TempoLimiteComandoSegundos })
        await using (var rd = await cmd.ExecuteReaderAsync(ct))
            while (await rd.ReadAsync(ct))
                Erro(rd.GetInt32(0), "milimetros",
                    $"CONFLITO_MESMA_VERSAO: Já existe um valor diferente para este local e período na versão {rd.GetString(2)} " +
                    $"({(rd.IsDBNull(1) ? "em falta" : rd.GetDecimal(1).ToMm())}). Uma versão publicada não muda: uma correcção chega como versão nova.");
        if (totalErros > 0) return Falhou();

        int gravadas, emFalta;
        await using (var cmd = new NpgsqlCommand("""
            WITH ins AS (
              INSERT INTO observacoes_precipitacao ("Id","FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim","Granularidade",
                "Milimetros","Qualidade","IngeridaEm","HashOrigem","HashBruto","CreatedAt")
              SELECT gen_random_uuid(), s.fonte, s.versao, s.local, s.inicio, s.fim, s.gran, s.mm, s.qual, @agora, @hash, s.hash_bruto, @agora
              FROM (SELECT DISTINCT ON (fonte, versao, local, inicio, fim) * FROM stg_observacoes ORDER BY fonte, versao, local, inicio, fim, linha) s
              ON CONFLICT ("FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim") DO NOTHING
              RETURNING "Milimetros")
            SELECT count(*)::int, (count(*) FILTER (WHERE "Milimetros" IS NULL))::int FROM ins
            """, conn, npgTx) { CommandTimeout = TempoLimiteComandoSegundos })
        {
            cmd.Parameters.AddWithValue("agora", clock.AgoraUtc);
            cmd.Parameters.AddWithValue("hash", hashFicheiro);
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            await rd.ReadAsync(ct);
            gravadas = rd.GetInt32(0);
            emFalta = rd.GetInt32(1);
        }
        await tx.CommitAsync(ct);
        if (gravadas > 0) fontesAfectadas.UnionWith(fontesFicheiro);
        versoesRecursos.Invalidar(IVersoesRecursos.Mapa); // o INSERT em massa não passa pelo SaveChanges
        return new ResultadoFicheiroMassa(nome, lidas, gravadas, lidas - gravadas, emFalta, locaisNovos.Count, 0, [], 0);

        ResultadoFicheiroMassa Falhou() => new(nome, lidas, 0, 0, 0, 0, totalErros, erros, 0);
    }

    /// <summary>Fecho dos dados (D5): os comandos em massa não usam o tempo limite por omissão (30 s), que cortava ficheiros grandes.</summary>
    public const int TempoLimiteComandoSegundos = 600;

    private static async Task Executar(NpgsqlConnection conn, NpgsqlTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, tx) { CommandTimeout = TempoLimiteComandoSegundos };
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // ---------------- Sem Postgres (testes): ingestão normal, mesmas regras ----------------

    private async Task<ResultadoFicheiroMassa> EmMemoriaAsync(StreamReader leitor, string nome, string hashFicheiro, HashSet<Guid> fontesAfectadas,
        CancellationToken ct)
    {
        var lista = new List<ObservacaoContrato>();
        var erros = new List<string>();
        var total = 0;
        var lidas = 0;
        await foreach (var linha in LeitorCanonicoStreaming.LerAsync(leitor, opcoesObs.CodigosEmFalta, ct))
        {
            if (linha.Observacao is { } o) { lidas++; lista.Add(o); continue; }
            if (linha.Erros.All(e => e.Campo is not ("cabecalho" or "ficheiro"))) lidas++;
            foreach (var e in linha.Erros) { total++; if (erros.Count < MaxExemplos) erros.Add($"linha {linha.Numero}: {e.Campo}: {e.Mensagem}"); }
        }
        if (total > 0) return new ResultadoFicheiroMassa(nome, lidas, 0, 0, 0, 0, total, erros, 0);
        try
        {
            var r = await observacoes.IngerirAsync(lista, hashFicheiro, ct);
            if (r.Gravadas > 0)
                foreach (var codigo in lista.Select(o => o.Fonte.ToUpperInvariant()).Distinct())
                    if (await context.FontesDados.AsNoTracking().FirstOrDefaultAsync(f => f.Codigo.ToUpper() == codigo, ct) is { } f)
                        fontesAfectadas.Add(f.Id);
            return new ResultadoFicheiroMassa(nome, r.Lidas, r.Gravadas, r.JaExistentes, r.EmFalta, r.LocaisCriados, 0, [], 0);
        }
        catch (ValidacaoException e)
        {
            var lista2 = e.Erros.SelectMany(kv => kv.Value.Select(v => $"{kv.Key}: {v}")).ToList();
            return new ResultadoFicheiroMassa(nome, lidas, 0, 0, 0, 0, lista2.Count, lista2.Take(MaxExemplos).ToList(), 0);
        }
    }
}
