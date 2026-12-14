using System.Data;
using System.IO.Compression;
using System.Security.Cryptography;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Uploads;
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
/// Ficheiros recebidos na tabela ficheiros_recebidos (bytea), nunca numa pasta servida. O upload vai primeiro para um
/// temporário que se apaga ao fechar (DeleteOnClose), com o hash e o tamanho calculados enquanto chega; só depois se
/// verifica o conteúdo. Em Postgres o bytea escreve-se e lê-se em streaming (sem o ficheiro inteiro em memória).
/// </summary>
public class ArmazenamentoFicheiros(AppDbContext context, IActorContext actor, IClock clock, OpcoesUploads opcoes) : IArmazenamentoFicheiros
{
    public async Task<FicheiroGuardado> GuardarAsync(Stream conteudo, string nome, string contrato, UsoPermitido uso,
        IReadOnlyCollection<TipoConteudo> aceites, CancellationToken ct)
    {
        var nomeSeguro = VerificacaoUpload.NomeSeguro(nome, opcoes.MaxComprimentoNome);
        await using var tmp = Temporario();
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long total = 0;
        int n;
        while ((n = await conteudo.ReadAsync(buffer, ct)) > 0)
        {
            total += n;
            if (total > opcoes.MaxBytes)
                throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro passa o máximo de {opcoes.MaxBytes} bytes.");
            sha.AppendData(buffer, 0, n);
            await tmp.WriteAsync(buffer.AsMemory(0, n), ct);
        }
        if (total == 0) throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "O ficheiro está vazio.");
        var hash = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();

        var tipo = await DetectarAsync(tmp, ct);
        VerificacaoUpload.Exigir(tipo, [.. aceites]);
        if (tipo == TipoConteudo.Zip)
        {
            tmp.Position = 0;
            await VerificacaoUpload.PercorrerZipAsync(tmp, opcoes, null, ct);
        }

        var existente = await ObterAsync(hash, ct);
        if (existente is not null) return existente with { Novo = false };

        tmp.Position = 0;
        var agora = clock.AgoraUtc;
        if (context.Database.IsNpgsql())
        {
            await AbrirLigacaoAsync(ct);
            try
            {
                await using var cmd = Comando("""
                    INSERT INTO ficheiros_recebidos ("Id","Hash","Nome","Contrato","Conteudo","RecebidoEm","RecebidoPor","CreatedAt","TamanhoBytes","UsoPermitido")
                    VALUES (@id,@hash,@nome,@contrato,@conteudo,@agora,@por,@agora,@tamanho,@uso)
                    ON CONFLICT ("Hash") DO NOTHING
                    """);
                cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                cmd.Parameters.AddWithValue("hash", hash);
                cmd.Parameters.AddWithValue("nome", nomeSeguro);
                cmd.Parameters.AddWithValue("contrato", contrato);
                cmd.Parameters.Add(new NpgsqlParameter("conteudo", NpgsqlDbType.Bytea) { Value = tmp, Size = (int)Math.Min(total, int.MaxValue) });
                cmd.Parameters.AddWithValue("agora", agora);
                cmd.Parameters.AddWithValue("por", actor.Nome.Length > 150 ? actor.Nome[..150] : actor.Nome);
                cmd.Parameters.AddWithValue("tamanho", total);
                cmd.Parameters.AddWithValue("uso", uso.ToString());
                await cmd.ExecuteNonQueryAsync(ct);
            }
            finally { await context.Database.CloseConnectionAsync(); }
        }
        else
        {
            var bytes = new byte[total];
            await tmp.ReadExactlyAsync(bytes, ct);
            await context.FicheirosRecebidos.AddAsync(new FicheiroRecebido
            {
                Hash = hash, Nome = nomeSeguro, Contrato = contrato, Conteudo = bytes, RecebidoEm = agora, RecebidoPor = actor.Nome,
                TamanhoBytes = total, UsoPermitido = uso
            }, ct);
            await context.SaveChangesAsync(ct);
        }
        return new FicheiroGuardado(hash, nomeSeguro, total, tipo, uso, true);
    }

    public async Task<Stream> AbrirAsync(string hash, CancellationToken ct)
    {
        if (!context.Database.IsNpgsql())
        {
            var f = await context.FicheirosRecebidos.AsNoTracking().FirstOrDefaultAsync(x => x.Hash == hash, ct)
                    ?? throw new NotFoundException("Ficheiro não encontrado.");
            return new MemoryStream(f.Conteudo, writable: false);
        }
        var tmp = Temporario();
        try
        {
            await AbrirLigacaoAsync(ct);
            try
            {
                await using var cmd = Comando("""SELECT "Conteudo" FROM ficheiros_recebidos WHERE "Hash" = @hash""");
                cmd.Parameters.AddWithValue("hash", hash);
                await using var r = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);
                if (!await r.ReadAsync(ct)) throw new NotFoundException("Ficheiro não encontrado.");
                await using var s = await r.GetStreamAsync(0, ct);
                await s.CopyToAsync(tmp, ct);
            }
            finally { await context.Database.CloseConnectionAsync(); }
            tmp.Position = 0;
            return tmp;
        }
        catch
        {
            await tmp.DisposeAsync();
            throw;
        }
    }

    public async Task<FicheiroGuardado?> ObterAsync(string hash, CancellationToken ct)
    {
        var f = await context.FicheirosRecebidos.AsNoTracking().Where(x => x.Hash == hash)
            .Select(x => new { x.Hash, x.Nome, x.TamanhoBytes, x.UsoPermitido }).FirstOrDefaultAsync(ct);
        if (f is null) return null;
        byte[] inicio;
        if (context.Database.IsNpgsql())
            inicio = await context.Database.SqlQuery<byte[]>($"""SELECT substring("Conteudo" from 1 for 4096) AS "Value" FROM ficheiros_recebidos WHERE "Hash" = {hash}""")
                .FirstAsync(ct);
        else
            inicio = (await context.FicheirosRecebidos.AsNoTracking().Where(x => x.Hash == hash).Select(x => x.Conteudo).FirstAsync(ct)).Take(4096).ToArray();
        return new FicheiroGuardado(f.Hash, f.Nome, f.TamanhoBytes, VerificacaoUpload.Detectar(inicio), f.UsoPermitido, false);
    }

    public async Task<bool> AlterarUsoAsync(string hash, UsoPermitido uso, CancellationToken ct)
    {
        var f = await context.FicheirosRecebidos.FirstOrDefaultAsync(x => x.Hash == hash, ct);
        if (f is null) return false;
        f.UsoPermitido = uso;
        return true; // grava com o SaveChanges de quem chamou (com a auditoria)
    }

    private static FileStream Temporario() =>
        new(Path.Combine(Path.GetTempPath(), $"cadelabs-{Guid.NewGuid():N}.tmp"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
            81920, FileOptions.DeleteOnClose | FileOptions.Asynchronous);

    /// <summary>Tipo pelos primeiros bytes; um zip com [Content_Types].xml e xl/ é um xlsx.</summary>
    private static async Task<TipoConteudo> DetectarAsync(FileStream f, CancellationToken ct)
    {
        f.Position = 0;
        var inicio = new byte[4096];
        var lidos = await f.ReadAtLeastAsync(inicio, inicio.Length, throwOnEndOfStream: false, ct);
        return VerificacaoUpload.Detectar(inicio.AsSpan(0, lidos), () =>
        {
            try
            {
                f.Position = 0;
                using var z = new ZipArchive(f, ZipArchiveMode.Read, leaveOpen: true);
                return z.Entries.Any(e => e.FullName == "[Content_Types].xml") && z.Entries.Any(e => e.FullName.StartsWith("xl/", StringComparison.Ordinal));
            }
            catch (InvalidDataException) { return false; }
        });
    }

    private async Task AbrirLigacaoAsync(CancellationToken ct) => await context.Database.OpenConnectionAsync(ct);

    private NpgsqlCommand Comando(string sql) =>
        new(sql, (NpgsqlConnection)context.Database.GetDbConnection(), (NpgsqlTransaction?)context.Database.CurrentTransaction?.GetDbTransaction());
}
