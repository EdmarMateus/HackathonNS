using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Volume;

public interface IImportacaoMassaService
{
    /// <summary>
    /// Recebe o ficheiro (CSV canónico ou zip de CSV canónicos) em streaming, guarda-o com hash em quarentena, audita e cria
    /// o trabalho de importação. Não lê o conteúdo para além do necessário para saber o tipo. Devolve logo (o pedido HTTP não espera).
    /// </summary>
    Task<ImportacaoRecebidaResponse> ReceberAsync(Stream conteudo, string nome, UsoPermitido? uso, CancellationToken ct);
    Task<bool> AlterarUsoAsync(string hash, UsoPermitido uso, string? motivo, CancellationToken ct);
}

public class ImportacaoMassaService(IArmazenamentoFicheiros armazenamento, ITrabalhoService trabalhos, IAuditoriaService auditoria,
    IActorContext actor, OpcoesUploads opcoes, IUnitOfWork unitOfWork) : IImportacaoMassaService
{
    public const string Contrato = "observacao_v1 (massa)";

    public async Task<ImportacaoRecebidaResponse> ReceberAsync(Stream conteudo, string nome, UsoPermitido? uso, CancellationToken ct)
    {
        if (uso is { } u && !Enum.IsDefined(u)) throw new ValidacaoException("USO_INVALIDO", "usoPermitido", "Livre ou Restrito.");
        var usoFinal = uso ?? opcoes.UsoPermitidoPorDefeito;
        FicheiroGuardado f;
        try
        {
            f = await armazenamento.GuardarAsync(conteudo, nome, Contrato, usoFinal, [TipoConteudo.Csv, TipoConteudo.Zip], ct);
        }
        catch (ValidacaoException e)
        {
            await auditoria.RegistarAsync(AccoesAuditoria.ReceberFicheiro, EntidadesAuditoria.FicheiroRecebido, null,
                $"Upload recusado: \"{VerificacaoUpload.NomeSeguro(nome, opcoes.MaxComprimentoNome)}\" ({e.Codigo}: {e.Message}). Nada foi guardado.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw;
        }
        var (trabalho, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.ImportarObservacoes, new EntradaImportacao(f.Hash, f.Nome), $"importar:{f.Hash}", ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberFicheiro, EntidadesAuditoria.FicheiroRecebido, null,
            $"Upload de \"{f.Nome}\" ({VerificacaoUpload.Nome(f.Tipo)}, {f.TamanhoBytes} bytes, sha256 {f.Hash}, uso {f.UsoPermitido.GetDescription().ToLowerInvariant()}): " +
            $"{(f.Novo ? "guardado em quarentena" : "já existia (mesmo hash)")}; trabalho de importação {trabalho.Id} ({trabalho.Estado.GetDescription().ToLowerInvariant()}).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new ImportacaoRecebidaResponse(f.Hash, f.Nome, f.TamanhoBytes, VerificacaoUpload.Nome(f.Tipo), f.UsoPermitido, f.Novo, trabalho);
    }

    public async Task<bool> AlterarUsoAsync(string hash, UsoPermitido uso, string? motivo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar o uso permitido de um ficheiro");
        if (!Enum.IsDefined(uso)) throw new ValidacaoException("USO_INVALIDO", "usoPermitido", "Livre ou Restrito.");
        if (string.IsNullOrWhiteSpace(motivo)) throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo (licença, autorização).");
        var antes = await armazenamento.ObterAsync(hash, ct) ?? throw new NotFoundException("Ficheiro não encontrado.");
        if (antes.UsoPermitido == uso) return false;
        await armazenamento.AlterarUsoAsync(hash, uso, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.AlterarUsoFicheiro, EntidadesAuditoria.FicheiroRecebido, null,
            $"sha256 {hash} (\"{antes.Nome}\"): uso antes {antes.UsoPermitido.GetDescription().ToLowerInvariant()}, depois {uso.GetDescription().ToLowerInvariant()}. Motivo: {motivo.Trim()}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }
}
