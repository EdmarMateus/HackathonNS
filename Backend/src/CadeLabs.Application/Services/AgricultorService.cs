using System.Net.Mail;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Telefone e NIF mascarados conforme o perfil (<see cref="MascaraDados"/>).</summary>
public class AgricultorService(IAgricultorRepository repository, IUnitOfWork unitOfWork, IActorContext actor,
    IAcessoDadosService acesso, IAuditoriaService auditoria, IClock clock)
    : IAgricultorService
{
    public async Task<AgricultorResponse> CreateAsync(CreateAgricultorRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();
        var email = request.Email?.Trim().ToLowerInvariant();
        var nif = request.Nif?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _))
            throw new DomainException("O e-mail é inválido.");

        // TODO: aplicar aqui a regra de formato do NIF (AGT)
        if (string.IsNullOrWhiteSpace(nif) || nif.Length > 20 || !nif.All(char.IsLetterOrDigit))
            throw new DomainException("O NIF é inválido.");

        if (await repository.ExistsByEmailAsync(email, ct))
            throw new DomainException("Já existe um agricultor com este e-mail.");

        if (await repository.ExistsByNifAsync(nif, ct))
            throw new DomainException("Já existe um agricultor com este NIF.");

        var agricultor = new Agricultor
        {
            Nome = nome,
            Email = email,
            Nif = nif,
            Telefone = request.Telefone?.Trim()
        };

        await repository.AddAsync(agricultor, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(agricultor);
    }

    public async Task<AgricultorResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var agricultor = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Agricultor não encontrado.");
        return ToResponse(agricultor);
    }

    public async Task<IReadOnlyList<AgricultorResponse>> ListAsync(CancellationToken ct) =>
        (await repository.ListAsync(ct)).Select(ToResponse).ToList();

    public async Task<ContaPagamentoResponse> GetContaAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Agricultor, id, ct);
        return Conta(await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Agricultor não encontrado."));
    }

    public async Task<ContaPagamentoResponse> DefinirContaAsync(Guid id, DefinirContaPagamentoRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Agricultor, id, ct);
        if (!MascaraDados.VeCompleto(actor, id)) throw new AccaoNaoPermitidaException("Só o próprio cliente ou o Operador mudam a conta de pagamento.", "CONTA_PAGAMENTO_PROIBIDA");
        var a = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Agricultor não encontrado.");
        if (!Enum.IsDefined(request.Tipo)) throw new ValidacaoException("CONTA_PAGAMENTO_INVALIDA", "tipo", "Escolha IBAN ou Multicaixa Express.");
        var numero = ContaPagamentoCalculator.Normalizar(request.Tipo, request.Numero);
        if (ContaPagamentoCalculator.Erro(request.Tipo, numero) is { } erro) throw new ValidacaoException("CONTA_PAGAMENTO_INVALIDA", "numero", erro);
        // Validação simulada: um formato válido conta como confirmado. Falta a consulta ao banco ou à EMIS.
        (a.ContaTipo, a.ContaNumero, a.ContaValidadaEm) = (request.Tipo, numero, clock.AgoraUtc);
        await auditoria.RegistarAsync(AccoesAuditoria.ValidarContaPagamento, EntidadesAuditoria.Agricultor, a.Id,
            $"Conta de pagamento {request.Tipo.GetDescription()} {MascaraDados.Mascarar(numero)} validada (simulação).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Conta(a);
    }

    private ContaPagamentoResponse Conta(Agricultor a) => new(a.ContaTipo, a.ContaTipo?.GetDescription(),
        MascaraDados.VeCompleto(actor, a.Id) ? a.ContaNumero : MascaraDados.MascararOpcional(a.ContaNumero), a.ContaValidadaEm is not null, a.ContaValidadaEm,
        a.ContaValidadaEm is null ? "Sem conta validada, uma indemnização não é paga automaticamente." : "Validação simulada: só se confirma o formato.");

    private AgricultorResponse ToResponse(Agricultor a) => MascaraDados.VeCompleto(actor, a.Id)
        ? new(a.Id, a.Nome, a.Email, a.Nif, a.Telefone)
        : new(a.Id, a.Nome, a.Email, MascaraDados.Mascarar(a.Nif), MascaraDados.MascararOpcional(a.Telefone));
}