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
    /// <summary>Contas internas (criar, bloquear, desactivar) e rotação da chave de assinatura dos tokens.</summary>
    public const string PodeGerirUtilizadores = "PodeGerirUtilizadores";
    /// <summary>Auditoria de segurança (entradas, bloqueios, sessões, contas, chaves), com IP e user-agent.</summary>
    public const string PodeVerAuditoriaSeguranca = "PodeVerAuditoriaSeguranca";
    /// <summary>Missões de inspecção atribuídas. TODO(P13c): endpoints de missões ainda não existem.</summary>
    public const string PodeVerMissoes = "PodeVerMissoes";

    public static readonly IReadOnlyDictionary<string, PerfilUtilizador[]> Matriz = new Dictionary<string, PerfilUtilizador[]>
    {
        [PodeCarregarDados] = [PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeHomologar] = [PerfilUtilizador.Gestor],
        [PodeConfigurar] = [PerfilUtilizador.Gestor],
        [PodeDecidir] = [PerfilUtilizador.Operador],
        [PodeVerCarteira] = [PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeVerDadosProprios] = [PerfilUtilizador.Cliente, PerfilUtilizador.Gestor, PerfilUtilizador.Operador],
        [PodeVerMissoes] = [PerfilUtilizador.Inspector, PerfilUtilizador.Gestor],
        [PodeGerirUtilizadores] = [PerfilUtilizador.Gestor],
        [PodeVerAuditoriaSeguranca] = [PerfilUtilizador.Gestor]
    };

    /// <summary>Limitação de pedidos dos uploads (por actor e IP).</summary>
    public const string LimiteUploads = "uploads";
    /// <summary>Limitação de pedidos dos endpoints públicos (por IP).</summary>
    public const string LimitePublico = "publico";
}
