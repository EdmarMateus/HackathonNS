namespace CadeLabs.Domain.Exceptions;

public class DomainException(string mensagem) : Exception(mensagem);
public class NotFoundException(string mensagem) : DomainException(mensagem);
/// <summary>O perfil de quem pediu não pode fazer esta acção (403).</summary>
public class AccaoNaoPermitidaException(string mensagem, string? codigo = null) : DomainException(mensagem)
{
    /// <summary>Código estável opcional (ex.: SEPARACAO_DE_FUNCOES); sem código o 403 sai como antes.</summary>
    public string? Codigo { get; } = codigo;
}
/// <summary>
/// Pedido inválido com código estável (ex.: IMPORTACAO_INVALIDA) e erros por campo.
/// A API devolve-o como ValidationProblemDetails (400) com a extensão "codigo".
/// </summary>
public class ValidacaoException(string codigo, string mensagem, IReadOnlyDictionary<string, string[]> erros)
    : DomainException(mensagem)
{
    public string Codigo { get; } = codigo;
    public IReadOnlyDictionary<string, string[]> Erros { get; } = erros;

    public ValidacaoException(string codigo, string campo, string mensagem)
        : this(codigo, mensagem, new Dictionary<string, string[]> { [campo] = [$"{codigo}: {mensagem}"] }) { }
}

/// <summary>
/// Pedido bem formado mas recusado por uma regra de negócio (422), com código estável (ex.: ZONA_SEM_COBERTURA) e erros por campo.
/// </summary>
public class RegraNegocioException(string codigo, string mensagem, IReadOnlyDictionary<string, string[]> erros)
    : ValidacaoException(codigo, mensagem, erros);

/// <summary>Autenticação recusada. A API devolve 401 com a extensão "codigo" (ex.: CREDENCIAIS_INVALIDAS).</summary>
public class AutenticacaoException(string codigo, string mensagem) : DomainException(mensagem)
{
    public string Codigo { get; } = codigo;
}

/// <summary>Demasiadas tentativas. A API devolve 429 com Retry-After e a extensão "codigo".</summary>
public class LimiteTentativasException(string codigo, string mensagem, int segundos) : DomainException(mensagem)
{
    public string Codigo { get; } = codigo;
    public int Segundos { get; } = segundos;
}

/// <summary>Conflito com o estado actual (409), com código estável (ex.: PROPOSTA_JA_EMITIDA).</summary>
public class ConflitoException(string codigo, string mensagem) : DomainException(mensagem)
{
    public string Codigo { get; } = codigo;
}

/// <summary>Fecho dos dados (D11 b): a base recusou uma linha por chave única (ex.: o mesmo evento gerado em dois pedidos ao mesmo tempo).</summary>
public class ChaveDuplicadaException(string mensagem) : ConflitoException("CHAVE_DUPLICADA", mensagem);

/// <summary>Importação por ficheiro: o ficheiro passa os limites (413). Erros por campo e código estável.</summary>
public class PedidoDemasiadoGrandeException(string codigo, string mensagem, IReadOnlyDictionary<string, string[]> erros)
    : ValidacaoException(codigo, mensagem, erros);

/// <summary>Importação por ficheiro: o conteúdo não se reconhece (422), com as colunas encontradas e os campos esperados.</summary>
public class ConteudoNaoReconhecidoException(string codigo, string mensagem, IReadOnlyDictionary<string, string[]> erros)
    : ValidacaoException(codigo, mensagem, erros);

/// <summary>Funcionalidade desligada por configuração (410), com código estável.</summary>
public class RecursoDesactivadoException(string codigo, string mensagem) : DomainException(mensagem)
{
    public string Codigo { get; } = codigo;
}
