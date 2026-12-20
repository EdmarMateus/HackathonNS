using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>Uma leitura diária já classificada. <paramref name="Mm"/> só existe nas válidas: em falta ou em quarentena nunca é zero.</summary>
public record LeituraInamet(DateOnly Data, decimal? Mm, QualidadeObservacao Qualidade, EstadoQualidadeObservacao Estado, string? Motivo, string Bruto);

/// <param name="Virtual">Ficheiro com sufixo VS: série estimada, não medida.</param>
public record FicheiroInamet(string Codigo, string Nome, string Municipio, Provincia Provincia, bool Virtual, double Latitude, double Longitude, double Altitude,
    string Hash, IReadOnlyList<LeituraInamet> Leituras);

/// <summary>
/// Importa data/INAMET para a base no arranque, sem Python, com as regras de tools/inamet_prep.py (A.7). Uma transacção por estação:
/// salta as que já têm este ficheiro (mesmo SHA-256) completo, por isso repetir não duplica e um arranque interrompido continua onde parou.
/// A versão do conjunto calcula-se como no script: as duas vias dão a mesma versão. Um ficheiro corrigido entra como versão nova.
/// </summary>
public class InametSeeder(AppDbContext context, IParametroActuarialRepository parametros, IAuditoriaService auditoria, IVersoesRecursos versoesRecursos,
    IClock clock, IConfiguration config, ILogger<InametSeeder> logger)
{
    public static readonly DateOnly Inicio = new(1991, 1, 1), Fim = new(2025, 12, 31);
    private const int TempoLimiteSegundos = 600;
    private const long Cadeado = 7_240_191_225; // a API de testes e a de produção partilham a base

    private static readonly HashSet<string> CodigosFalta = ["", "NA", "NAN", "NULL", "-", "-99", "-99.9", "-999", "-999.0", "-9999"];
    private static readonly Dictionary<string, Provincia> Provincias = new()
    {
        ["Huila"] = Provincia.Huila, ["Cuanza-Sul"] = Provincia.CuanzaSul, ["Icolo-e-Bengo"] = Provincia.IcoloEBengo
    };
    /// <summary>Ficheiro → código, nome e município: a mesma lista de tools/estacoes_inamet.py.</summary>
    private static readonly Dictionary<string, (string Codigo, string Nome, string Municipio)> Estacoes = new()
    {
        ["CaculoVS"] = ("INAMET-CALULO-VS", "INAMET Calulo (virtual)", "Calulo"),
        ["Cela_Bambuca"] = ("INAMET-CELA-BAMBUCA", "INAMET Cela Bambuca", "Cela"),
        ["Cela_EEAC"] = ("INAMET-CELA-EEAC", "INAMET Cela EEAC", "Cela"),
        ["Gabela"] = ("INAMET-GABELA", "INAMET Gabela", "Gabela"),
        ["MussendeVS"] = ("INAMET-MUSSENDE-VS", "INAMET Mussende (virtual)", "Mussende"),
        ["CacondaVS"] = ("INAMET-CACONDA-VS", "INAMET Caconda (virtual)", "Caconda"),
        ["ChipindoVS"] = ("INAMET-CHIPINDO-VS", "INAMET Chipindo (virtual)", "Chipindo"),
        ["DongoVS"] = ("INAMET-DONGO-VS", "INAMET Dongo (virtual)", "Dongo"),
        ["LibongueVS"] = ("INAMET-LIBONGUE-VS", "INAMET Libongue (virtual)", "Libongue"),
        ["Mapunda"] = ("INAMET-MAPUNDA", "INAMET Mapunda", "Mapunda"),
        ["QuipindoVS"] = ("INAMET-QUIPINDO-VS", "INAMET Quipindo (virtual)", "Quipindo"),
        ["Quiminha"] = ("INAMET-QUIMINHA", "INAMET Quiminha", "Quiminha"),
        ["Zango"] = ("INAMET-ZANGO", "INAMET Zango", "Zango")
    };

    /// <summary>Linhas novas por estação (0: já estava). Vazio quando não há pasta, base PostgreSQL ou fonte INAMET.</summary>
    public async Task<IReadOnlyDictionary<string, int>> ImportarAsync(CancellationToken ct)
    {
        var resultado = new Dictionary<string, int>();
        if (!context.Database.IsNpgsql()) return resultado;
        if (LocalizarPasta(config) is not { } pasta)
        {
            logger.LogWarning("INAMET: pasta data/INAMET não encontrada; as séries das estações não foram importadas.");
            return resultado;
        }
        var fonte = await context.FontesDados.AsNoTracking().FirstOrDefaultAsync(f => f.Codigo == CatalogoFontes.Inamet, ct);
        if (fonte is null)
        {
            logger.LogWarning("INAMET: a fonte {Fonte} ainda não existe na base (falta o seed); as séries não foram importadas.", CatalogoFontes.Inamet);
            return resultado;
        }
        var maximo = (await LeitorParametros.ObterAsync(parametros, [CodigosParametros.QualidadeMaxDiarioMm], clock.Hoje, ct))[CodigosParametros.QualidadeMaxDiarioMm].Valor;

        var ficheiros = Listar(pasta);
        var versao = Versao(ficheiros.ToDictionary(f => f.Codigo, f => f.Hash));
        foreach (var f in ficheiros)
        {
            var novas = await ImportarEstacaoAsync(f.Caminho, f.Codigo, f.Hash, fonte.Id, versao, maximo, ct);
            context.ChangeTracker.Clear();
            resultado[f.Codigo] = novas;
        }
        logger.LogInformation("INAMET: {Estacoes} estações verificadas, {Linhas} linhas novas, versão {Versao}.", resultado.Count, resultado.Values.Sum(), versao);
        if (resultado.Values.Any(n => n > 0)) versoesRecursos.Invalidar(IVersoesRecursos.Mapa); // o COPY não passa pelo SaveChanges
        if (resultado.Count > 0) await ActivarFonteAsync(versao, ct);
        return resultado;
    }

    /// <summary>
    /// Depois de uma importação completa o INAMET passa a decidir: fonte activa e Principal. Só uma vez por versão dos dados: se um Gestor a
    /// desactivar depois, o arranque seguinte não lhe desfaz a decisão. Devolve falso se esta versão já tinha sido tratada.
    /// </summary>
    public async Task<bool> ActivarFonteAsync(string versao, CancellationToken ct)
    {
        await using var tx = context.Database.IsNpgsql() ? await context.Database.BeginTransactionAsync(ct) : null;
        if (tx is not null) await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({Cadeado})", ct);
        var marca = $"ativado pelo sistema após importação, versão {versao}";
        var fonte = await context.FontesDados.FirstAsync(f => f.Codigo == CatalogoFontes.Inamet, ct);
        if (await context.RegistosAuditoria.AnyAsync(r => r.Accao == AccoesAuditoria.AlterarEstadoFonte && r.EntidadeId == fonte.Id && r.Detalhe!.Contains(marca), ct)) return false;

        var antes = Resumo(fonte);
        (fonte.Activa, fonte.Papel) = (true, PapelFonte.Principal);
        if (fonte.Estado is EstadoFonte.Quarentena or EstadoFonte.Sombra) fonte.Estado = EstadoFonte.Provisoria; // fora destes estados nenhuma fonte decide
        fonte.Justificacao = FontesObservacoesSeed.JustificacaoInamet;
        await auditoria.RegistarSistemaAsync(AccoesAuditoria.AlterarEstadoFonte, EntidadesAuditoria.FonteDados, fonte.Id,
            $"INAMET {marca}. Antes: {antes}. Depois: {Resumo(fonte)}.", ct);
        await context.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        logger.LogInformation("INAMET activado como fonte principal, versão {Versao}.", versao);
        return true;

        static string Resumo(FonteDados f) => $"{f.Papel.GetDescription()} · {f.Estado.GetDescription()} · {(f.Activa ? "activa" : "inactiva")}";
    }

    private async Task<int> ImportarEstacaoAsync(string caminho, string codigo, string hash, Guid fonteId, string versao, decimal maximo, CancellationToken ct)
    {
        await using var tx = await context.Database.BeginTransactionAsync(ct);
        var conn = (NpgsqlConnection)context.Database.GetDbConnection();
        var npgTx = (NpgsqlTransaction)tx.GetDbTransaction();
        await Executar("SELECT pg_advisory_xact_lock(@c)", ("c", Cadeado));

        var dias = Fim.DayNumber - Inicio.DayNumber + 1;
        var local = await context.LocaisObservacao.FirstOrDefaultAsync(l => l.Codigo == codigo, ct);
        if (local is not null && await context.ObservacoesPrecipitacao.CountAsync(o => o.LocalObservacaoId == local.Id && o.FonteDadosId == fonteId && o.HashOrigem == hash, ct) >= dias)
        {
            logger.LogInformation("INAMET {Estacao}: sem alterações ({Dias} dias já gravados).", codigo, dias);
            return 0;
        }

        var f = Ler(caminho, maximo);
        if (local is null) context.LocaisObservacao.Add(local = new LocalObservacao { Codigo = codigo, Tipo = TipoLocalObservacao.Estacao });
        // O estado (validada, suspensa…) é decisão de pessoas: só se preenche ao criar.
        (local.Latitude, local.Longitude, local.Altitude, local.Virtual, local.Provincia) = (f.Latitude, f.Longitude, f.Altitude, f.Virtual, f.Provincia);
        local.Regiao ??= CatalogoProvincias.RegiaoClimatica(f.Provincia);
        local.Municipio ??= f.Municipio;
        local.MunicipioNormalizado ??= NomeEstacao.Normalizar(f.Municipio);
        local.OrigemCoordenadas = OrigemCoordenadas.Informada;

        var estacao = await context.EstacoesMeteorologicas.FirstOrDefaultAsync(e => e.Codigo == codigo, ct);
        if (estacao is null) context.EstacoesMeteorologicas.Add(estacao = new EstacaoMeteorologica { Codigo = codigo, Fonte = OrigemDados.Inamet });
        (estacao.Nome, estacao.Provincia, estacao.Latitude, estacao.Longitude, estacao.Altitude) = (f.Nome, f.Provincia, f.Latitude, f.Longitude, f.Altitude);

        var conjunto = await context.VersoesConjuntoDados.FirstOrDefaultAsync(v => v.FonteDadosId == fonteId && v.Versao == versao, ct);
        if (conjunto is null)
            context.VersoesConjuntoDados.Add(conjunto = new VersaoConjuntoDados { FonteDadosId = fonteId, Versao = versao, Estado = EstadoVersao.Final });
        await context.SaveChangesAsync(ct);

        await Executar("""
            CREATE TEMP TABLE stg_inamet (dia date NOT NULL, mm numeric(12,4), qualidade text NOT NULL, estado text NOT NULL, motivo text, bruto text) ON COMMIT DROP
            """);
        await using (var copy = await conn.BeginBinaryImportAsync("COPY stg_inamet (dia, mm, qualidade, estado, motivo, bruto) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var x in f.Leituras)
            {
                await copy.StartRowAsync(ct);
                await copy.WriteAsync(x.Data, NpgsqlDbType.Date, ct);
                if (x.Mm is { } mm) await copy.WriteAsync(mm, NpgsqlDbType.Numeric, ct); else await copy.WriteNullAsync(ct);
                await copy.WriteAsync(x.Qualidade.ToString(), NpgsqlDbType.Text, ct);
                await copy.WriteAsync(x.Estado.ToString(), NpgsqlDbType.Text, ct);
                if (x.Motivo is { } motivo) await copy.WriteAsync(motivo, NpgsqlDbType.Text, ct); else await copy.WriteNullAsync(ct);
                if (x.Bruto.Length > 0) await copy.WriteAsync(x.Bruto, NpgsqlDbType.Text, ct); else await copy.WriteNullAsync(ct);
            }
            await copy.CompleteAsync(ct);
        }
        var novas = await Executar("""
            INSERT INTO observacoes_precipitacao ("Id","FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim","Granularidade","Milimetros","Qualidade",
              "IngeridaEm","HashOrigem","HashBruto","EstadoQualidade","MotivoQualidade","ValorBruto","UnidadeOriginal","OrigemDados","CreatedAt")
            SELECT gen_random_uuid(), @fonte, @versao, @local, dia, dia, 'Diaria', mm, qualidade, @agora, @hash, @hash, estado, motivo, bruto, 'mm', 'real', @agora FROM stg_inamet
            ON CONFLICT ("FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim") DO NOTHING
            """, ("fonte", fonteId), ("versao", conjunto.Id), ("local", local.Id), ("agora", clock.AgoraUtc), ("hash", hash));
        int Contar(Func<LeituraInamet, bool> p) => f.Leituras.Count(p);
        int falta = Contar(x => x.Qualidade == QualidadeObservacao.EmFalta), quarentena = Contar(x => x.Estado == EstadoQualidadeObservacao.Suspeita);
        var tipo = f.Virtual ? "virtual" : "medida";
        await auditoria.RegistarSistemaAsync(AccoesAuditoria.ImportarObservacoes, EntidadesAuditoria.LocalObservacao, local.Id,
            $"Série INAMET da estação {codigo} ({tipo}): {novas} linhas novas, {falta} dias em falta, {quarentena} em quarentena. Versão {versao}, sha256 {hash}.", ct);
        await context.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        logger.LogInformation("INAMET {Estacao} ({Tipo}): {Linhas} linhas importadas, {Falta} em falta, {Quarentena} em quarentena.", codigo, tipo, novas, falta, quarentena);
        return novas;

        async Task<int> Executar(string sql, params (string Nome, object Valor)[] ps)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, npgTx) { CommandTimeout = TempoLimiteSegundos };
            foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v);
            return await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    // ---------------- Leitura dos ficheiros (pura) ----------------

    /// <summary>Inamet:Pasta, senão DATA_DIR/INAMET, senão data/INAMET a subir a partir da aplicação (repositório ou imagem Docker).</summary>
    public static string? LocalizarPasta(IConfiguration config)
    {
        if (config["Inamet:Pasta"] is { Length: > 0 } p) return Directory.Exists(p) ? p : null;
        if (config["DATA_DIR"] is { Length: > 0 } d && Directory.Exists(Path.Combine(d, "INAMET"))) return Path.Combine(d, "INAMET");
        foreach (var inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            for (var x = new DirectoryInfo(inicio); x is not null; x = x.Parent)
                if (Directory.Exists(Path.Combine(x.FullName, "data", "INAMET"))) return Path.Combine(x.FullName, "data", "INAMET");
        return null;
    }

    private List<(string Caminho, string Codigo, string Hash)> Listar(string pasta)
    {
        var r = new List<(string, string, string)>();
        foreach (var caminho in Directory.EnumerateFiles(pasta, "*.csv", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Estacoes.TryGetValue(Path.GetFileNameWithoutExtension(caminho), out var e) && Provincias.ContainsKey(PastaDe(caminho)))
                r.Add((caminho, e.Codigo, Sha256(File.ReadAllBytes(caminho))));
            else logger.LogWarning("INAMET: {Ficheiro} não está na lista de estações do piloto e foi ignorado.", Path.GetFileName(caminho));
        }
        return r;
    }

    private static string PastaDe(string caminho) => Path.GetFileName(Path.GetDirectoryName(caminho)) ?? "";
    private static string Sha256(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();

    /// <summary>Igual a versao_conjunto() do script: só muda se algum ficheiro mudar.</summary>
    public static string Versao(IReadOnlyDictionary<string, string> hashes) =>
        $"inamet-1991-2025-{Sha256(Encoding.UTF8.GetBytes(string.Concat(hashes.OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => $"{h.Key}:{h.Value}\n"))))[..12]}";

    /// <summary>Uma leitura por dia do calendário: dia sem linha fica em falta; dia repetido com valores diferentes fica em quarentena.</summary>
    public static FicheiroInamet Ler(string caminho, decimal maximoMm)
    {
        var bytes = File.ReadAllBytes(caminho);
        var stem = Path.GetFileNameWithoutExtension(caminho);
        var (codigo, nome, municipio) = Estacoes[stem];
        using var leitor = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        var colunas = (leitor.ReadLine() ?? "").Split(',').Select(c => c.Trim()).ToList();
        int Coluna(string n) => colunas.IndexOf(n) is >= 0 and var i ? i : throw new InvalidDataException($"{stem}.csv: falta a coluna \"{n}\".");
        int cData = Coluna("Date"), cMm = Coluna("Precipitation"), cLat = Coluna("Lat."), cLon = Coluna("Lon."), cAlt = Coluna("Alt.");

        var porDia = new Dictionary<DateOnly, LeituraInamet>();
        double[]? ponto = null;
        while (leitor.ReadLine() is { } linha)
        {
            var c = linha.Split(',');
            if (c.Length <= cData || c[cData].Trim() is not { Length: > 0 } textoData) continue;
            ponto ??= [.. new[] { cLat, cLon, cAlt }.Select(i => double.Parse(c[i], NumberStyles.Float, CultureInfo.InvariantCulture))];
            var dia = DateOnly.ParseExact(textoData, textoData.Contains('/') ? "dd/MM/yyyy" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var x = Classificar(dia, c.Length > cMm ? c[cMm] : "", maximoMm);
            if (porDia.TryGetValue(dia, out var antes) && antes.Bruto != x.Bruto)
                x = Quarentena(dia, $"{antes.Bruto}|{x.Bruto}", "Dia repetido com valores diferentes");
            porDia[dia] = x;
        }
        if (ponto is null) throw new InvalidDataException($"{stem}.csv não tem linhas de dados.");
        var leituras = Enumerable.Range(0, Fim.DayNumber - Inicio.DayNumber + 1).Select(i => Inicio.AddDays(i))
            .Select(d => porDia.GetValueOrDefault(d) ?? Classificar(d, "", maximoMm)).ToList();
        return new(codigo, nome, municipio, Provincias[PastaDe(caminho)], stem.EndsWith("VS", StringComparison.Ordinal), ponto[0], ponto[1], ponto[2], Sha256(bytes), leituras);
    }

    public static LeituraInamet Classificar(DateOnly dia, string texto, decimal maximoMm)
    {
        var bruto = texto.Trim();
        if (CodigosFalta.Contains(bruto.ToUpperInvariant()))
            return new(dia, null, QualidadeObservacao.EmFalta, EstadoQualidadeObservacao.Valida, null, bruto);
        if (!decimal.TryParse(bruto, NumberStyles.Float, CultureInfo.InvariantCulture, out var mm)) return Quarentena(dia, bruto, "Valor não numérico");
        if (mm < 0) return Quarentena(dia, bruto, "Valor negativo");
        return mm > maximoMm ? Quarentena(dia, bruto, $"Acima de {maximoMm.ToString("0.##", CultureInfo.InvariantCulture)} mm/dia")
            : new(dia, mm, QualidadeObservacao.Actualizado, EstadoQualidadeObservacao.Valida, null, bruto);
    }

    /// <summary>O valor fica só em ValorBruto: nenhum cálculo o soma até o INAMET confirmar.</summary>
    private static LeituraInamet Quarentena(DateOnly dia, string bruto, string motivo) =>
        new(dia, null, QualidadeObservacao.Suspeito, EstadoQualidadeObservacao.Suspeita, motivo, bruto.Length > 40 ? bruto[..40] : bruto);
}
