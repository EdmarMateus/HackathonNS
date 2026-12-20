using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IParametroActuarialService
{
    Task<IReadOnlyList<ParametroActuarialResponse>> ListAsync(CancellationToken ct) => ListAsync(null, null, ct);
    Task<IReadOnlyList<ParametroActuarialResponse>> ListAsync(EstadoParametro? estado, EscopoParametro? escopo, CancellationToken ct);
    Task<ParametroActuarialResponse> GetAsync(string codigo, CancellationToken ct);
    /// <summary>Altera um parâmetro: cria uma versão nova (as anteriores ficam) e regista antes, depois e motivo na auditoria.</summary>
    Task<ParametroActuarialResponse> AlterarAsync(string codigo, AlterarParametroRequest request, CancellationToken ct);
    /// <summary>Regras comerciais (prémio, indemnização, capital e venda) em vigor, com o valor inicial de cada uma.</summary>
    Task<IReadOnlyList<RegraSeguroResponse>> RegrasSeguroAsync(CancellationToken ct);
    /// <summary>Altera as regras comerciais em conjunto: valida o resultado todo e grava tudo ou nada. Vale só para os seguros seguintes.</summary>
    Task<IReadOnlyList<RegraSeguroResponse>> AlterarRegrasSeguroAsync(AlterarRegrasSeguroRequest request, CancellationToken ct);
    /// <summary>Versões do parâmetro, da mais recente para a mais antiga.</summary>
    Task<IReadOnlyList<ParametroVersaoResponse>> ListVersoesAsync(string codigo, CancellationToken ct);
    /// <summary>O que ainda é Ilustrativo ou Provisório, com a pergunta a fazer à NOSSA.</summary>
    Task<IReadOnlyList<ParametroPendenteResponse>> PendentesAsync(CancellationToken ct);
    /// <summary>Importa a tabela da NOSSA. Com gravar=false só mostra o antes e o depois; com gravar=true grava se não houver erros.</summary>
    Task<ImportacaoParametrosResponse> ImportarCsvAsync(string csv, bool gravar, CancellationToken ct);
    /// <summary>Contagem por estado dos pendentes, e quantos estão sem justificação ou sem fonte.</summary>
    Task<ParametrosPendentesResumoResponse> PendentesResumoAsync(CancellationToken ct);
    /// <summary>CSV modelo: cabeçalho e os parâmetros por confirmar com os valores em vigor (texto sem fórmulas).</summary>
    Task<string> ModeloCsvAsync(CancellationToken ct);

    /// <summary>
    /// Regista que versão de cada parâmetro a entidade usou (não grava: quem chama faz SaveChanges). Num produto, os parâmetros
    /// que não são Oficial nem Calibrado precisam de motivo (PARAMETRO_ILUSTRATIVO_SEM_MOTIVO). Devolve os avisos PARAMETRO_ILUSTRATIVO.
    /// Chamado ao publicar um produto, ao emitir a apólice, na proposta e ao processar um evento (T1 da noite).
    /// TODO(P3): avisos PARAMETRO_ILUSTRATIVO no painel.
    /// </summary>
    Task<IReadOnlyList<string>> RegistarUsoAsync(TipoEntidadeParametro tipo, Guid entidadeId, IReadOnlyCollection<ParametroActuarial> usados,
        IReadOnlyDictionary<string, string>? motivos, CancellationToken ct);
    /// <summary>
    /// Parâmetros em vigor hoje entre os códigos pedidos. Os que faltam não lançam aqui: os fluxos antigos ainda calculam com os
    /// números do ProdutoSeguro, e só o cálculo que lê um parâmetro dá PARAMETRO_EM_FALTA (LeitorParametros).
    /// </summary>
    Task<IReadOnlyList<ParametroActuarial>> EmVigorAsync(IEnumerable<string> codigos, CancellationToken ct);

    /// <summary>Avisos PARAMETRO_ILUSTRATIVO dos códigos pedidos, sem gravar nada (simulação e cotação).</summary>
    async Task<IReadOnlyList<string>> AvisosAsync(IEnumerable<string> codigos, CancellationToken ct) =>
        Parametros.RegrasParametro.Avisos(await EmVigorAsync(codigos, ct));

    /// <summary>As versões exactas que a entidade usou, para refazer o cálculo antigo.</summary>
    Task<IReadOnlyList<ParametroVersaoResponse>> UsadosAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct);
}
