using System.Net.Mail;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Contas: registo de Clientes, entrada, quem sou, alteração de palavra-passe e gestão de contas internas pelo Gestor.
/// Nunca regista palavras-passe nem tokens (nem nos logs, nem na auditoria).
/// </summary>
public class ContaService(
    IUtilizadorRepository utilizadores,
    ISessaoUtilizadorRepository sessoes,
    IContextoPedido pedido,
    IAgricultorRepository agricultores,
    IEmissorTokens emissor,
    IMatrizPermissoes matriz,
    IAuditoriaService auditoria,
    IAuditoriaSegurancaService seguranca,
    IActorContext actor,
    IClock clock,
    OpcoesContas opcoes,
    IUnitOfWork unitOfWork) : IContaService
{
    public const string CredenciaisInvalidas = "CREDENCIAIS_INVALIDAS";
    public const string RegistoIndisponivel = "REGISTO_INDISPONIVEL";
    public const string SessaoInvalida = "SESSAO_INVALIDA";
    public const string RenovacaoConcorrente = "RENOVACAO_CONCORRENTE";
    private const int MaxNome = 150;

    public async Task<UtilizadorResponse> RegistarClienteAsync(RegistarClienteRequest request, CancellationToken ct)
    {
        var email = PoliticaPalavraPasse.NormalizarEmail(request.Email);
        var nome = request.NomeCompleto?.Trim() ?? string.Empty;
        var nif = request.Nif?.Trim().ToUpperInvariant() ?? string.Empty;
        var erros = ValidarDados(email, nome, request.PalavraPasse, PerfilUtilizador.Cliente);
        if (nif.Length is 0 or > 20 || !nif.All(char.IsLetterOrDigit))
            erros["nif"] = ["O NIF é inválido."];
        Lancar(erros);

        // A mesma resposta para todos os conflitos: o registo não serve para descobrir contas ou agricultores.
        if (await utilizadores.GetByEmailAsync(email, ct) is not null)
            throw Indisponivel();
        var agricultor = await agricultores.GetByEmailAsync(email, ct);
        if (agricultor is not null)
        {
            // Liga só se o NIF também bater certo e o agricultor ainda não tiver conta.
            // TODO(P13b): confirmar o email antes de ligar (recuperação e verificação por email ficam para depois).
            if (!string.Equals(agricultor.Nif, nif, StringComparison.OrdinalIgnoreCase)
                || await utilizadores.ExisteParaAgricultorAsync(agricultor.Id, ct))
                throw Indisponivel();
        }
        else
        {
            if (await agricultores.ExistsByNifAsync(nif, ct))
                throw Indisponivel();
            agricultor = new Agricultor { Nome = nome, Email = email, Nif = nif, Telefone = request.Telefone?.Trim() };
            await agricultores.AddAsync(agricultor, ct);
        }

        var utilizador = Novo(email, nome, PerfilUtilizador.Cliente, agricultor.Id, request.PalavraPasse);
        await utilizadores.AddAsync(utilizador, ct);
        await auditoria.RegistarAsync("ContaCriada", nameof(Utilizador), utilizador.Id,
            $"Registo de Cliente (agricultor {agricultor.Id}).", ct);
        await seguranca.RegistarAsync(TipoEventoSeguranca.ContaCriada, utilizador.Id, email, "Registo público de Cliente.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(utilizador);
    }

    public async Task<SessaoResponse> EntrarAsync(EntrarRequest request, CancellationToken ct)
    {
        var email = PoliticaPalavraPasse.NormalizarEmail(request.Email);
        var palavraPasse = request.PalavraPasse ?? string.Empty;
        var utilizador = email.Length == 0 ? null : await utilizadores.GetByEmailAsync(email, ct);
        if (utilizador is null)
        {
            HashPalavraPasse.VerificarFalso(palavraPasse, opcoes.IteracoesPbkdf2);
            throw Credenciais();
        }
        if (!HashPalavraPasse.Verificar(palavraPasse, utilizador.PasswordHash))
            throw Credenciais();
        // Só depois da palavra-passe certa: dizer que a conta está inactiva não revela nada a quem não a conhece.
        if (utilizador.Estado != EstadoUtilizador.Activo)
            throw new AutenticacaoException("CONTA_INACTIVA", "Esta conta está bloqueada ou desactivada.");

        if (HashPalavraPasse.PrecisaActualizar(utilizador.PasswordHash, opcoes.IteracoesPbkdf2))
            utilizador.PasswordHash = HashPalavraPasse.Gerar(palavraPasse, opcoes.IteracoesPbkdf2);
        utilizador.UltimoLoginEm = clock.AgoraUtc;
        return await AbrirSessaoAsync(utilizador, Guid.NewGuid(), ct);
    }

    /// <summary>
    /// Rotação: o refresh apresentado é revogado (Rodada) e nasce outro na mesma família. Um refresh já rodado que volte a
    /// aparecer revoga a família inteira (alguém o copiou). Todos os erros são SESSAO_INVALIDA (401).
    /// </summary>
    public async Task<SessaoResponse> RenovarAsync(RenovarRequest request, CancellationToken ct)
    {
        var token = request.RefreshToken?.Trim() ?? string.Empty;
        var sessao = token.Length == 0 ? null : await sessoes.GetByHashAsync(TokensRefresh.Hash(token), ct);
        if (sessao is null)
            throw Sessao();
        var agora = clock.AgoraUtc;
        if (sessao.RevogadoEm is not null)
        {
            if (sessao.MotivoRevogacao == MotivoRevogacaoSessao.Rodada)
            {
                // Dois pedidos de renovação quase ao mesmo tempo (vários separadores): dentro da tolerância não é roubo.
                if (opcoes.SegundosToleranciaRenovacao > 0
                    && agora - sessao.RevogadoEm.Value <= TimeSpan.FromSeconds(opcoes.SegundosToleranciaRenovacao))
                    throw new AutenticacaoException(RenovacaoConcorrente,
                        "Esta sessão acabou de ser renovada noutro pedido. Use o token novo dessa resposta.");
                await sessoes.RevogarFamiliaAsync(sessao.FamiliaId, MotivoRevogacaoSessao.Reutilizacao, agora, ct);
                await auditoria.RegistarSistemaAsync("RefreshReutilizado", nameof(Utilizador), sessao.UtilizadorId,
                    $"Refresh já usado apresentado outra vez: família {sessao.FamiliaId} revogada. IP {pedido.Ip ?? "?"}.", ct);
                await seguranca.RegistarAsync(TipoEventoSeguranca.RefreshReutilizado, sessao.UtilizadorId, null,
                    $"Refresh já usado apresentado outra vez: família {sessao.FamiliaId} revogada.", ct);
                await unitOfWork.SaveChangesAsync(ct);
            }
            throw Sessao();
        }
        if (sessao.ExpiraEm <= agora)
            throw Sessao();
        var utilizador = await utilizadores.GetByIdAsync(sessao.UtilizadorId, ct);
        if (utilizador is null || utilizador.Estado != EstadoUtilizador.Activo)
        {
            await sessoes.RevogarFamiliaAsync(sessao.FamiliaId, MotivoRevogacaoSessao.UtilizadorInactivo, agora, ct);
            throw Sessao();
        }

        sessao.RevogadoEm = agora;
        sessao.MotivoRevogacao = MotivoRevogacaoSessao.Rodada;
        return await AbrirSessaoAsync(utilizador, sessao.FamiliaId, ct);
    }

    public async Task SairAsync(SairRequest? request, CancellationToken ct)
    {
        var agora = clock.AgoraUtc;
        var familias = new Dictionary<Guid, Guid>(); // família → dono
        if (!string.IsNullOrWhiteSpace(request?.RefreshToken)
            && await sessoes.GetByHashAsync(TokensRefresh.Hash(request.RefreshToken.Trim()), ct) is { } porRefresh)
            familias[porRefresh.FamiliaId] = porRefresh.UtilizadorId;
        if (actor.SessaoId is { } sid && await sessoes.GetByIdAsync(sid, ct) is { } porToken)
            familias[porToken.FamiliaId] = porToken.UtilizadorId;
        // Sair fecha a família (a sessão e as suas renovações); as outras sessões do utilizador continuam.
        foreach (var (familia, dono) in familias)
        {
            if (await sessoes.RevogarFamiliaAsync(familia, MotivoRevogacaoSessao.Saida, agora, ct) > 0)
                await seguranca.RegistarAsync(TipoEventoSeguranca.Saida, dono, null, $"Saída: família {familia} revogada.", ct);
        }
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<EuResponse> EuAsync(CancellationToken ct)
    {
        if (await UtilizadorActualAsync(ct) is { } u)
            return new EuResponse(u.Id, u.Email, u.NomeCompleto, u.Perfil, u.AgricultorId, matriz.Para(u.Perfil));
        // Tokens do emissor local e cabeçalho X-Demo-Perfil (desenvolvimento): sem conta, vem tudo das claims.
        var perfil = PerfisAcesso.DeActor(actor.Perfil)
            ?? throw new AutenticacaoException("NAO_AUTENTICADO", "Sem utilizador autenticado.");
        return new EuResponse(null, null, actor.Nome, perfil, actor.AgricultorId, matriz.Para(perfil));
    }

    public async Task AlterarPalavraPasseAsync(AlterarPalavraPasseRequest request, CancellationToken ct)
    {
        var u = await UtilizadorActualAsync(ct)
            ?? throw new AccaoNaoPermitidaException("Só uma conta registada pode alterar a palavra-passe.");
        if (!HashPalavraPasse.Verificar(request.PalavraPasseActual ?? string.Empty, u.PasswordHash))
            throw new ValidacaoException("PALAVRA_PASSE_ACTUAL_ERRADA", "palavraPasseActual", "A palavra-passe actual não está certa.");
        var erros = PoliticaPalavraPasse.Validar(request.PalavraPasseNova, u.Email, u.Perfil, opcoes).ToList();
        if (request.PalavraPasseNova == request.PalavraPasseActual)
            erros.Add("A nova palavra-passe tem de ser diferente da actual.");
        if (erros.Count > 0)
            throw new ValidacaoException("PALAVRA_PASSE_FRACA", "Palavra-passe inválida.",
                new Dictionary<string, string[]> { ["palavraPasseNova"] = [.. erros] });

        u.PasswordHash = HashPalavraPasse.Gerar(request.PalavraPasseNova!, opcoes.IteracoesPbkdf2);
        u.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync("PalavraPasseAlterada", nameof(Utilizador), u.Id, "Palavra-passe alterada pelo próprio; sessões revogadas.", ct);
        await seguranca.RegistarAsync(TipoEventoSeguranca.PalavraPasseAlterada, u.Id, null, "Alterada pelo próprio; sessões revogadas.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        await sessoes.RevogarDoUtilizadorAsync(u.Id, MotivoRevogacaoSessao.PalavraPasseAlterada, clock.AgoraUtc, ct);
    }

    public async Task<UtilizadorResponse> CriarUtilizadorAsync(CriarUtilizadorRequest request, CancellationToken ct)
    {
        var email = PoliticaPalavraPasse.NormalizarEmail(request.Email);
        var nome = request.NomeCompleto?.Trim() ?? string.Empty;
        var erros = ValidarDados(email, nome, request.PalavraPasse, request.Perfil);
        if (!Enum.IsDefined(request.Perfil) || request.Perfil == PerfilUtilizador.Cliente)
            erros["perfil"] = ["Indique Gestor, Operador ou Inspector (os Clientes registam-se em /auth/registar)."];
        Lancar(erros);
        if (await utilizadores.GetByEmailAsync(email, ct) is not null)
            throw new ValidacaoException("EMAIL_EM_USO", "email", "Já existe uma conta com este email.");

        var utilizador = Novo(email, nome, request.Perfil, null, request.PalavraPasse);
        await utilizadores.AddAsync(utilizador, ct);
        await auditoria.RegistarAsync("ContaCriada", nameof(Utilizador), utilizador.Id, $"Conta {request.Perfil} criada pelo Gestor.", ct);
        await seguranca.RegistarAsync(TipoEventoSeguranca.ContaCriada, utilizador.Id, email, $"Conta {request.Perfil} criada pelo Gestor.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(utilizador);
    }

    public const int TamanhoPaginaMaximo = 100;
    private const int TamanhoPaginaPorOmissao = 20;

    /// <summary>Lista para o Gestor. Nunca devolve hash, tokens, telefone nem NIF (UtilizadorResponse não os tem).</summary>
    public async Task<PaginaNumeradaResponse<UtilizadorResponse>> ListarUtilizadoresAsync(PerfilUtilizador? perfil, EstadoUtilizador? estado,
        string? pesquisa, int? pagina, int? tamanho, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (pagina is < 1) erros["pagina"] = ["A página começa em 1."];
        if (tamanho is < 1 or > TamanhoPaginaMaximo) erros["tamanho"] = [$"O tamanho vai de 1 a {TamanhoPaginaMaximo}."];
        if (perfil is { } p && !Enum.IsDefined(p)) erros["perfil"] = ["Perfil desconhecido."];
        if (estado is { } e && !Enum.IsDefined(e)) erros["estado"] = ["Estado desconhecido."];
        if (pesquisa?.Length > MaxNome) erros["pesquisa"] = [$"No máximo {MaxNome} caracteres."];
        if (erros.Count > 0)
            throw new ValidacaoException("FILTRO_INVALIDO", "Filtros inválidos.", erros);
        var n = pagina ?? 1;
        var t = tamanho ?? TamanhoPaginaPorOmissao;
        var (itens, total) = await utilizadores.ListAsync(perfil, estado, pesquisa, (n - 1) * t, t, ct);
        return new PaginaNumeradaResponse<UtilizadorResponse>(itens.Select(ToResponse).ToList(), n, t, total);
    }

    public async Task<UtilizadorResponse> ObterUtilizadorAsync(Guid id, CancellationToken ct) =>
        ToResponse(await utilizadores.GetByIdAsync(id, ct) ?? throw new NotFoundException("Utilizador não encontrado."));

    public async Task<UtilizadorResponse> MudarEstadoAsync(Guid id, MudarEstadoUtilizadorRequest request, CancellationToken ct)
    {
        var motivo = request.Motivo?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(request.Estado))
            throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Estado desconhecido.");
        if (motivo.Length is < 3 or > 500)
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo (3 a 500 caracteres).");
        var u = await utilizadores.GetByIdAsync(id, ct) ?? throw new NotFoundException("Utilizador não encontrado.");
        if (actor.Sub == u.Id.ToString())
            throw new AccaoNaoPermitidaException("Não pode mudar o estado da sua própria conta.");

        var antes = u.Estado;
        u.Estado = request.Estado;
        if (request.Estado == EstadoUtilizador.Activo)
        {
            u.TentativasFalhadas = 0;
            u.BloqueadoAte = null;
        }
        u.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync("EstadoUtilizadorAlterado", nameof(Utilizador), u.Id, $"{antes} → {u.Estado}. Motivo: {motivo}", ct);
        await seguranca.RegistarAsync(TipoEventoSeguranca.EstadoContaAlterado, u.Id, null, $"{antes} → {u.Estado}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        if (u.Estado != EstadoUtilizador.Activo)
            await sessoes.RevogarDoUtilizadorAsync(u.Id, MotivoRevogacaoSessao.UtilizadorInactivo, clock.AgoraUtc, ct);
        return ToResponse(u);
    }

    private async Task<SessaoResponse> AbrirSessaoAsync(Utilizador utilizador, Guid familiaId, CancellationToken ct)
    {
        var refresh = TokensRefresh.Gerar();
        var sessao = new SessaoUtilizador
        {
            UtilizadorId = utilizador.Id,
            FamiliaId = familiaId,
            HashRefresh = TokensRefresh.Hash(refresh),
            CreatedAt = clock.AgoraUtc,
            ExpiraEm = clock.AgoraUtc.AddDays(Math.Max(1, opcoes.DiasValidadeRefresh)),
            Ip = Cortar(pedido.Ip, 64),
            UserAgent = Cortar(pedido.UserAgent, 300)
        };
        await sessoes.AddAsync(sessao, ct);
        await unitOfWork.SaveChangesAsync(ct);
        var acesso = emissor.EmitirAcesso(utilizador.Id.ToString(), utilizador.Perfil, utilizador.NomeCompleto, utilizador.AgricultorId,
            sessao.Id, familiaId);
        return new SessaoResponse(acesso.Token, "Bearer", acesso.ExpiraEm, utilizador.Perfil, refresh, sessao.ExpiraEm);
    }

    private static string? Cortar(string? s, int max) => s is null ? null : s.Length > max ? s[..max] : s;

    private static AutenticacaoException Sessao() => new(SessaoInvalida, "Sessão inválida ou expirada. Entre outra vez.");

    private async Task<Utilizador?> UtilizadorActualAsync(CancellationToken ct) =>
        Guid.TryParse(actor.Sub, out var id) ? await utilizadores.GetByIdAsync(id, ct) : null;

    private Utilizador Novo(string email, string nome, PerfilUtilizador perfil, Guid? agricultorId, string palavraPasse) => new()
    {
        Email = email,
        NomeCompleto = nome,
        Perfil = perfil,
        AgricultorId = agricultorId,
        Estado = EstadoUtilizador.Activo,
        PasswordHash = HashPalavraPasse.Gerar(palavraPasse, opcoes.IteracoesPbkdf2),
        CreatedAt = clock.AgoraUtc
    };

    private Dictionary<string, string[]> ValidarDados(string email, string nome, string? palavraPasse, PerfilUtilizador perfil)
    {
        var erros = new Dictionary<string, string[]>();
        if (email.Length is 0 or > MaxNome || !MailAddress.TryCreate(email, out _))
            erros["email"] = ["O email é inválido."];
        if (nome.Length is < 2 or > MaxNome)
            erros["nomeCompleto"] = [$"Indique o nome completo (2 a {MaxNome} caracteres)."];
        if (PoliticaPalavraPasse.Validar(palavraPasse, email, perfil, opcoes) is { Count: > 0 } p)
            erros["palavraPasse"] = [.. p];
        return erros;
    }

    private static void Lancar(Dictionary<string, string[]> erros)
    {
        if (erros.Count > 0)
            throw new ValidacaoException("DADOS_CONTA_INVALIDOS", "Dados da conta inválidos.", erros);
    }

    private static AutenticacaoException Credenciais() => new(CredenciaisInvalidas, "Email ou palavra-passe errados.");

    private static ValidacaoException Indisponivel() =>
        new(RegistoIndisponivel, "email", "Não foi possível registar com estes dados. Se já tem conta, entre; se não, contacte a NOSSA.");

    public static UtilizadorResponse ToResponse(Utilizador u) =>
        new(u.Id, u.Email, u.NomeCompleto, u.Perfil, u.AgricultorId, u.Estado, u.CreatedAt, u.UltimoLoginEm);
}
