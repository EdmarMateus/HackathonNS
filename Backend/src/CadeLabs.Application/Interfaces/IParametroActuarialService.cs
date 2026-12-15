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
    /// <summary>Versões do parâmetro, da mais recente para a mais antiga.</summary>
    Task<IReadOnlyList<ParametroVersaoResponse>> ListVersoesAsync(string codigo, CancellationToken ct);
    /// <summary>O que ainda é Ilustrativo ou Provisório, com a pergunta a fazer à NOSSA.</summary>
    Task<IReadOnlyList<ParametroPendenteResponse>> PendentesAsync(CancellationToken ct);
    /// <summary>Importa a tabela da NOSSA. Com gravar=false só mostra o antes e o depois; com gravar=true grava se não houver erros.</summary>
    Task<ImportacaoParametrosResponse> ImportarCsvAsync(string csv, bool gravar, CancellationToken ct);

    /// <summary>
    /// Regista que versão de cada parâmetro a entidade usou (não grava: quem chama faz SaveChanges). Num produto, os parâmetros
    /// que não são Oficial nem Calibrado precisam de motivo (PARAMETRO_ILUSTRATIVO_SEM_MOTIVO). Devolve os avisos PARAMETRO_ILUSTRATIVO.
    /// TODO(P3): chamar ao publicar um produto, ao simular, ao emitir a apólice e ao processar um evento, e mostrar os avisos
    /// PARAMETRO_ILUSTRATIVO nessas respostas e no painel (hoje nenhum destes fluxos lê parâmetros; os números estão em ProdutoSeguro).
    /// </summary>
    Task<IReadOnlyList<string>> RegistarUsoAsync(TipoEntidadeParametro tipo, Guid entidadeId, IReadOnlyCollection<ParametroActuarial> usados,
        IReadOnlyDictionary<string, string>? motivos, CancellationToken ct);
    /// <summary>As versões exactas que a entidade usou, para refazer o cálculo antigo.</summary>
    Task<IReadOnlyList<ParametroVersaoResponse>> UsadosAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct);
}
