using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Protecção contra abuso à volta do <see cref="ContaService"/>:
/// - limite de pedidos por conta (email) em entrar e registar, com qualquer resultado;
/// - bloqueio temporário crescente depois de 5 falhas seguidas (1, 5 e 15 minutos).
/// Emails sem conta seguem as mesmas regras (em memória), para o comportamento não revelar quais existem.
/// O limite por IP é a política de limitação de pedidos dos endpoints públicos (IP real via X-Forwarded-For).
/// TODO(P13b): com várias instâncias, os contadores (IContadoresTentativas, em memória) não são partilhados (os bloqueios das contas estão na BD).
/// </summary>
public class ContaServiceComProteccao(
    ContaService interno,
    IUtilizadorRepository utilizadores,
    IContadoresTentativas contadores,
    IAuditoriaSegurancaService seguranca,
    IClock clock,
    OpcoesProteccaoEntrada opcoes,
    OpcoesContas contas,
    IUnitOfWork unitOfWork) : IContaService
{
    public const string ContaBloqueada = "CONTA_BLOQUEADA_TEMPORARIAMENTE";
    public const string LimitePedidos = "LIMITE_PEDIDOS";

    public async Task<SessaoResponse> EntrarAsync(EntrarRequest request, CancellationToken ct)
    {
        var email = PoliticaPalavraPasse.NormalizarEmail(request.Email);
        LimitarPorConta("entrar", email);
        var agora = clock.AgoraUtc;
        var utilizador = email.Length == 0 ? null : await utilizadores.GetByEmailAsync(email, ct);
        var chaveSemConta = $"auth:falhas:{email}";
        var bloqueadoAte = utilizador is not null ? utilizador.BloqueadoAte : contadores.Bloqueio(chaveSemConta);
        if (bloqueadoAte > agora)
        {
            HashPalavraPasse.VerificarFalso(request.PalavraPasse ?? string.Empty, contas.IteracoesPbkdf2); // mesmo tempo
            await seguranca.RegistarAsync(TipoEventoSeguranca.EntradaFalhada, utilizador?.Id, email,
                $"Recusada: bloqueio temporário até {bloqueadoAte:yyyy-MM-ddTHH:mm:ssZ}.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw Bloqueada(bloqueadoAte.Value - agora);
        }

        try
        {
            var sessao = await interno.EntrarAsync(request, ct);
            if (utilizador is not null && (utilizador.TentativasFalhadas > 0 || utilizador.BloqueadoAte is not null))
            {
                utilizador.TentativasFalhadas = 0;
                utilizador.BloqueadoAte = null;
            }
            await seguranca.RegistarAsync(TipoEventoSeguranca.EntradaComSucesso, utilizador?.Id, email, "Entrada com email e palavra-passe.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            return sessao;
        }
        catch (AutenticacaoException ex) when (ex.Codigo == ContaService.CredenciaisInvalidas)
        {
            TimeSpan? duracao;
            if (utilizador is not null)
            {
                utilizador.TentativasFalhadas++;
                duracao = RegraBloqueio.Duracao(utilizador.TentativasFalhadas, opcoes);
                if (duracao is { } d) utilizador.BloqueadoAte = agora + d;
            }
            else
            {
                duracao = RegraBloqueio.Duracao(contadores.Incrementar(chaveSemConta, TimeSpan.FromHours(1)), opcoes);
                if (duracao is { } d) contadores.Bloquear(chaveSemConta, agora + d);
            }
            await seguranca.RegistarAsync(TipoEventoSeguranca.EntradaFalhada, utilizador?.Id, email,
                utilizador is null ? "Credenciais inválidas (email sem conta)." : "Credenciais inválidas.", ct);
            if (duracao is { } bloqueio)
                await seguranca.RegistarAsync(TipoEventoSeguranca.BloqueioTemporario, utilizador?.Id, email,
                    $"Bloqueio de {bloqueio.TotalMinutes:0} min depois de falhas seguidas.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            // A falha que provoca o bloqueio continua a ser CREDENCIAIS_INVALIDAS; o bloqueio vê-se na tentativa seguinte.
            throw;
        }
        catch (AutenticacaoException ex)
        {
            // Palavra-passe certa mas conta bloqueada ou desactivada pelo Gestor.
            await seguranca.RegistarAsync(TipoEventoSeguranca.EntradaFalhada, utilizador?.Id, email, $"Recusada: {ex.Codigo}.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw;
        }
    }

    public Task<UtilizadorResponse> RegistarClienteAsync(RegistarClienteRequest request, CancellationToken ct)
    {
        LimitarPorConta("registar", PoliticaPalavraPasse.NormalizarEmail(request.Email));
        return interno.RegistarClienteAsync(request, ct);
    }

    public Task<SessaoResponse> RenovarAsync(RenovarRequest request, CancellationToken ct) => interno.RenovarAsync(request, ct);
    public Task SairAsync(SairRequest? request, CancellationToken ct) => interno.SairAsync(request, ct);
    public Task<EuResponse> EuAsync(CancellationToken ct) => interno.EuAsync(ct);
    public Task AlterarPalavraPasseAsync(AlterarPalavraPasseRequest request, CancellationToken ct) => interno.AlterarPalavraPasseAsync(request, ct);
    public Task<UtilizadorResponse> CriarUtilizadorAsync(CriarUtilizadorRequest request, CancellationToken ct) => interno.CriarUtilizadorAsync(request, ct);
    public Task<PaginaNumeradaResponse<UtilizadorResponse>> ListarUtilizadoresAsync(PerfilUtilizador? perfil, EstadoUtilizador? estado,
        string? pesquisa, int? pagina, int? tamanho, CancellationToken ct) =>
        interno.ListarUtilizadoresAsync(perfil, estado, pesquisa, pagina, tamanho, ct);
    public Task<UtilizadorResponse> ObterUtilizadorAsync(Guid id, CancellationToken ct) => interno.ObterUtilizadorAsync(id, ct);
    public Task<UtilizadorResponse> MudarEstadoAsync(Guid id, MudarEstadoUtilizadorRequest request, CancellationToken ct) =>
        interno.MudarEstadoAsync(id, request, ct);

    /// <summary>Janela de 1 minuto por operação e email, a contar do primeiro pedido (não da viragem do minuto).</summary>
    private void LimitarPorConta(string operacao, string email)
    {
        var total = contadores.Incrementar($"auth:{operacao}:{email}", TimeSpan.FromMinutes(1));
        if (total > Math.Max(1, opcoes.PedidosPorContaPorMinuto))
            throw new LimiteTentativasException(LimitePedidos, "Demasiadas tentativas para esta conta. Tente dentro de 1 minuto.", 60);
    }

    private static LimiteTentativasException Bloqueada(TimeSpan falta) =>
        new(ContaBloqueada, "Demasiadas tentativas falhadas. Conta bloqueada temporariamente.", (int)Math.Ceiling(falta.TotalSeconds));
}
