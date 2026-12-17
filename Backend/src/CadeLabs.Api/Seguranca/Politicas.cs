using CadeLabs.Domain.Enums;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Políticas nomeadas. Os endpoints referem só o nome; os perfis aceites por cada política decidem-se aqui (matriz única).
/// Sem política no endpoint aplica-se a de reserva: qualquer utilizador autenticado. Públicos só com [AllowAnonymous].
/// </summary>
public static class Politicas
{
    /// <summary>Uploads, importações e validação de lotes de dados.</summary>
    public const string PodeCarregarDados = "PodeCarregarDados";
    /// <summary>Homologar fontes e modelos.</summary>
    public const string PodeHomologar = "PodeHomologar";
    /// <summary>Configurar produtos, fontes, mapeamentos e parâmetros; registar recursos de dados.</summary>
    public const string PodeConfigurar = "PodeConfigurar";
    /// <summary>Decidir eventos em revisão, casos e indemnizações.</summary>
    public const string PodeDecidir = "PodeDecidir";
    /// <summary>Ver e gerir a carteira (agricultores, fazendas, parcelas, apólices, painel, auditoria, dados).</summary>
    public const string PodeVerCarteira = "PodeVerCarteira";
    /// <summary>Endpoints que o Cliente também usa (sempre limitados aos seus dados).</summary>
    public const string PodeVerDadosProprios = "PodeVerDadosProprios";
    /// <summary>
    /// Fazendas e parcelas: o Cliente cria, lê e edita só as suas (o AgricultorId vem do token); Gestor e Operador toda a carteira.
    /// </summary>
    public const string PodeGerirPropriaCarteira = "PodeGerirPropriaCarteira";
    /// <summary>
    /// Emitir a apólice de uma proposta paga. O Cliente só nas suas propostas (verificação por objecto no PropostaService).
    /// D3: a confirmar com a NOSSA; para voltar a só funcionários, tirar o Cliente desta linha da matriz.
    /// </summary>
    public const string PodeEmitirApolice = "PodeEmitirApolice";
    /// <summary>Contas internas (criar, bloquear, desactivar) e rotação da chave de assinatura dos tokens.</summary>
    public const string PodeGerirUtilizadores = "PodeGerirUtilizadores";
    /// <summary>Auditoria de segurança (entradas, bloqueios, sessões, contas, chaves), com IP e user-agent.</summary>
    public const string PodeVerAuditoriaSeguranca = "PodeVerAuditoriaSeguranca";
    /// <summary>Ver missões: o Inspector só as suas (filtro no MissaoService); Gestor e Operador todas.</summary>
    public const string PodeVerMissoes = "PodeVerMissoes";
    /// <summary>Criar e cancelar missões de inspecção.</summary>
    public const string PodeGerirMissoes = "PodeGerirMissoes";
    /// <summary>Iniciar uma missão e enviar o relatório (só o Inspector a quem foi atribuída).</summary>
    public const string PodeExecutarMissoes = "PodeExecutarMissoes";
    /// <summary>A7: autorizar ou rejeitar pagamentos de indemnização (com separação de funções no serviço).</summary>
    public const string PodeAutorizarPagamentos = "PodeAutorizarPagamentos";

    public static readonly IReadOnlyDictionary<string, PerfilUtilizador[]> Matriz = new Dictionary<string, PerfilUtilizador[]>
    {
        [PodeCarregarDados] = [PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeHomologar] = [PerfilUtilizador.Gestor],
        [PodeConfigurar] = [PerfilUtilizador.Gestor],
        [PodeDecidir] = [PerfilUtilizador.Operador],
        [PodeVerCarteira] = [PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeVerDadosProprios] = [PerfilUtilizador.Cliente, PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeGerirPropriaCarteira] = [PerfilUtilizador.Cliente, PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeEmitirApolice] = [PerfilUtilizador.Cliente, PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeVerMissoes] = [PerfilUtilizador.Inspector, PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeGerirMissoes] = [PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeExecutarMissoes] = [PerfilUtilizador.Inspector],
        [PodeAutorizarPagamentos] = [PerfilUtilizador.Gestor],
        [PodeGerirUtilizadores] = [PerfilUtilizador.Gestor],
        [PodeVerAuditoriaSeguranca] = [PerfilUtilizador.Gestor]
    };

    /// <summary>Limitação de pedidos dos uploads (por actor e IP).</summary>
    public const string LimiteUploads = "uploads";
    /// <summary>Limitação de pedidos dos endpoints públicos (por IP).</summary>
    public const string LimitePublico = "publico";
}
