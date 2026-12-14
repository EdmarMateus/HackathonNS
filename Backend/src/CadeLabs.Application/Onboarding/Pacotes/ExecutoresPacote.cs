using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Onboarding.Pacotes;

/// <summary>Valida cada ficheiro de um pacote. Idempotente: repetir regrava os mesmos relatórios.</summary>
public class ValidarPacoteExecutor(IPacoteImportacaoService service) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.ValidarPacote;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct) =>
        await service.ExecutarValidacaoAsync(EntradaTrabalho.Ler<EntradaPacote>(trabalho).PacoteId, progresso, ct);
}

/// <summary>Aceita os ficheiros validados de um pacote. Idempotente: a ingestão não duplica observações já gravadas.</summary>
public class AceitarPacoteExecutor(IPacoteImportacaoService service) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.AceitarPacote;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct) =>
        await service.ExecutarAceitacaoAsync(EntradaTrabalho.Ler<EntradaPacote>(trabalho).PacoteId, trabalho.Id, progresso, ct);
}
