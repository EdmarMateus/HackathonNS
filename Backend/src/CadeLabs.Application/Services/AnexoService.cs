using System.Security.Cryptography;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Ficheiro recebido no pedido (a Api lê o multipart; aqui só os bytes e os metadados).</summary>
public record FicheiroAnexo(string NomeFicheiro, byte[] Conteudo, string? Legenda, DateTime? CapturadoEm, double? Latitude, double? Longitude);

public record ConteudoAnexo(string NomeFicheiro, string TipoConteudo, byte[] Conteudo);

/// <summary>B3: evidências das missões e anexos dos casos (JPG, PNG ou WebP reconhecidos pelos bytes; nunca SVG).</summary>
public interface IAnexoService
{
    /// <summary>Carrega; o mesmo ficheiro (sha256) no mesmo recurso devolve o existente com Duplicado = true.</summary>
    Task<AnexoResponse> CarregarAsync(DonoAnexo dono, Guid donoId, FicheiroAnexo ficheiro, CancellationToken ct);
    Task<IReadOnlyList<AnexoResponse>> ListAsync(DonoAnexo dono, Guid donoId, CancellationToken ct);
    Task<ConteudoAnexo> ConteudoAsync(DonoAnexo dono, Guid donoId, Guid anexoId, CancellationToken ct);
    Task RemoverAsync(DonoAnexo dono, Guid donoId, Guid anexoId, CancellationToken ct);
}

public class AnexoService(
    IAnexoRepository anexos,
    IMissaoRepository missoes,
    ICasoRepository casos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    OpcoesCampo? opcoes = null) : IAnexoService
{
    public const string TipoInvalido = "TIPO_FICHEIRO_INVALIDO";
    public const string Demasiado = "FICHEIRO_DEMASIADO_GRANDE";
    public const string Limite = "LIMITE_ANEXOS";
    public const string Fechado = "ANEXOS_FECHADOS";
    private readonly OpcoesCampo _opcoes = opcoes ?? new OpcoesCampo();

    /// <summary>Tipo pelos primeiros bytes (não pela extensão nem pelo Content-Type do cliente). Desconhecido: null.</summary>
    public static (string Tipo, string Extensao)? TipoPelosBytes(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ("image/jpeg", "jpg");
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ("image/png", "png");
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return ("image/webp", "webp");
        return null;
    }

    public async Task<AnexoResponse> CarregarAsync(DonoAnexo dono, Guid donoId, FicheiroAnexo ficheiro, CancellationToken ct)
    {
        await ExigirEscritaAsync(dono, donoId, ct);
        if (ficheiro.Conteudo.Length == 0)
            throw new ValidacaoException(TipoInvalido, "ficheiro", "O ficheiro está vazio.");
        if (ficheiro.Conteudo.LongLength > _opcoes.AnexoMaxBytes)
            throw new PedidoDemasiadoGrandeException(Demasiado, "Ficheiro demasiado grande.",
                new Dictionary<string, string[]> { ["ficheiro"] = [$"Máximo {_opcoes.AnexoMaxBytes / 1024} KB por ficheiro."] });
        var tipo = TipoPelosBytes(ficheiro.Conteudo) ?? throw new ValidacaoException(TipoInvalido, "ficheiro",
            "Só fotografias JPG, PNG ou WebP (o conteúdo não corresponde a nenhum destes formatos).");
        if (ficheiro.Latitude is < -90 or > 90 || ficheiro.Longitude is < -180 or > 180 || (ficheiro.Latitude is null) != (ficheiro.Longitude is null))
            throw new ValidacaoException("ANEXO_INVALIDO", "latitude", "Indique latitude e longitude válidas, ou nenhuma.");

        var sha = Convert.ToHexString(SHA256.HashData(ficheiro.Conteudo)).ToLowerInvariant();
        if (await anexos.GetPorShaAsync(dono, donoId, sha, ct) is { } existente)
            return ToResponse(existente) with { Duplicado = true };
        if (await anexos.ContarAsync(dono, donoId, ct) >= _opcoes.AnexosMaxPorRecurso)
            throw new ConflitoException(Limite, $"Já tem {_opcoes.AnexosMaxPorRecurso} ficheiros: remova um antes de carregar outro.");

        var nomeBase = Path.GetFileNameWithoutExtension(ficheiro.NomeFicheiro ?? "");
        nomeBase = new string(nomeBase.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ' ').ToArray()).Trim();
        if (nomeBase.Length == 0) nomeBase = "fotografia";
        if (nomeBase.Length > 80) nomeBase = nomeBase[..80];
        var anexo = new Anexo
        {
            Dono = dono, DonoId = donoId, NomeFicheiro = $"{nomeBase}.{tipo.Extensao}", TipoConteudo = tipo.Tipo, Tamanho = ficheiro.Conteudo.LongLength,
            Sha256 = sha, Conteudo = ficheiro.Conteudo, Legenda = Cortar(ficheiro.Legenda?.Trim(), 500),
            CapturadoEm = ficheiro.CapturadoEm?.ToUniversalTime(), Latitude = ficheiro.Latitude, Longitude = ficheiro.Longitude,
            CarregadoPor = Cortar(actor.Nome, 150) ?? "", CarregadoPorSub = Cortar(actor.Sub, 200), CreatedAt = clock.AgoraUtc
        };
        await anexos.AddAsync(anexo, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CarregarAnexo, EntidadesAuditoria.Anexo, anexo.Id,
            $"{dono} {donoId}: {anexo.TipoConteudo}, {anexo.Tamanho} bytes, sha256 {sha[..12]}….", ct);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ChaveDuplicadaException)
        {
            // Dois carregamentos do mesmo ficheiro em simultâneo: o índice único (dono, sha256) deixa passar só um.
            anexos.Remover(anexo);
            if (await anexos.GetPorShaAsync(dono, donoId, sha, ct) is { } outro) return ToResponse(outro) with { Duplicado = true };
            throw;
        }
        return ToResponse(anexo);
    }

    public async Task<IReadOnlyList<AnexoResponse>> ListAsync(DonoAnexo dono, Guid donoId, CancellationToken ct)
    {
        await ExigirLeituraAsync(dono, donoId, ct);
        return (await anexos.ListAsync(dono, donoId, ct)).Select(ToResponse).ToList();
    }

    public async Task<ConteudoAnexo> ConteudoAsync(DonoAnexo dono, Guid donoId, Guid anexoId, CancellationToken ct)
    {
        await ExigirLeituraAsync(dono, donoId, ct);
        var a = await anexos.GetAsync(dono, donoId, anexoId, ct) ?? throw new NotFoundException("Anexo não encontrado.");
        return new ConteudoAnexo(a.NomeFicheiro, a.TipoConteudo, a.Conteudo);
    }

    public async Task RemoverAsync(DonoAnexo dono, Guid donoId, Guid anexoId, CancellationToken ct)
    {
        await ExigirEscritaAsync(dono, donoId, ct);
        var a = await anexos.GetAsync(dono, donoId, anexoId, ct) ?? throw new NotFoundException("Anexo não encontrado.");
        // Nos casos, o agricultor só remove o que ele próprio carregou.
        if (dono == DonoAnexo.Caso && actor.Perfil == PerfilActor.Agricultor && a.CarregadoPorSub != actor.Sub)
            throw new AccaoNaoPermitidaException("Só remove os anexos que carregou.");
        anexos.Remover(a);
        await auditoria.RegistarAsync(AccoesAuditoria.RemoverAnexo, EntidadesAuditoria.Anexo, a.Id, $"{dono} {donoId}: {a.NomeFicheiro} removido.", ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Missão: o Inspector dono e o staff lêem; Caso: o agricultor dono e o staff (rascunho só o dono). Outro: 404.</summary>
    private async Task ExigirLeituraAsync(DonoAnexo dono, Guid donoId, CancellationToken ct)
    {
        switch (dono)
        {
            case DonoAnexo.Missao:
                var m = await missoes.GetByIdAsync(donoId, ct);
                if (m is null || !(EhStaff() || InspectorDe(m))) throw new NotFoundException("Missão não encontrada.");
                break;
            case DonoAnexo.Caso:
                var c = await casos.GetByIdAsync(donoId, ct);
                if (c is null || !(AgricultorDe(c) || (EhStaff() && c.Estado != EstadoCaso.Rascunho))) throw new NotFoundException("Processo não encontrado.");
                break;
            default:
                throw new NotFoundException("Recurso não encontrado.");
        }
    }

    /// <summary>Missão: só o Inspector dono e até o relatório ser enviado; Caso: o agricultor dono ou o staff, até à decisão.</summary>
    private async Task ExigirEscritaAsync(DonoAnexo dono, Guid donoId, CancellationToken ct)
    {
        switch (dono)
        {
            case DonoAnexo.Missao:
                var m = await missoes.GetByIdAsync(donoId, ct);
                if (m is null || !InspectorDe(m)) throw new NotFoundException("Missão não encontrada.");
                if (m.Estado == EstadoMissao.Cancelada || RegrasMissaoCampo.RelatorioFechado(m) || (m.Estado == EstadoMissao.Concluida && m.EstadoRelatorio is null))
                    throw new ConflitoException(Fechado, "O relatório já foi enviado: as evidências já não se alteram.");
                break;
            case DonoAnexo.Caso:
                var c = await casos.GetByIdAsync(donoId, ct);
                if (c is null || !(AgricultorDe(c) || (EhStaff() && c.Estado != EstadoCaso.Rascunho))) throw new NotFoundException("Processo não encontrado.");
                if (c.Estado is EstadoCaso.Decidido or EstadoCaso.Concluido)
                    throw new ConflitoException(Fechado, "O processo já está decidido: os anexos já não se alteram.");
                break;
            default:
                throw new NotFoundException("Recurso não encontrado.");
        }
    }

    private bool EhStaff() => actor.Perfil is PerfilActor.Gestor or PerfilActor.Operador;
    private bool InspectorDe(Missao m) => actor.Perfil == PerfilActor.Inspector && Guid.TryParse(actor.Sub, out var s) && s == m.InspectorId;
    private bool AgricultorDe(Caso c) => actor.Perfil == PerfilActor.Agricultor && actor.AgricultorId == c.AgricultorId;

    private static AnexoResponse ToResponse(Anexo a) => new(a.Id, a.Dono, a.DonoId, a.NomeFicheiro, a.TipoConteudo, a.Tamanho, a.Sha256,
        a.Legenda, a.CapturadoEm, a.Latitude, a.Longitude, a.CarregadoPor, a.CreatedAt,
        a.Dono == DonoAnexo.Missao ? $"/api/v1/missoes/{a.DonoId}/evidencias/{a.Id}/conteudo" : $"/api/v1/casos/{a.DonoId}/anexos/{a.Id}/conteudo");

    private static string? Cortar(string? s, int max) => string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
}
