using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Simulação do Anexo A. O período, a referência, a normal, os limites e o capital são escolhidos pelo sistema.</summary>
/// <param name="Capital">Opcional: um capital mais baixo do que o capital-padrão (custo de produção × área).</param>
/// <param name="ParcelaCulturaId">Qual das culturas da parcela se segura (consórcio). Alternativa: <paramref name="Cultura"/>.</param>
/// <param name="FonteAgua">O cliente declara que tem fonte de água. Só conta se o Gestor ligar esse ajuste.</param>
/// <param name="Alternativa">Uma das alternativas propostas quando a taxa passa o máximo.</param>
public record CreateCotacaoRequest(Guid ParcelaId, decimal? Capital = null, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null, bool FonteAgua = false, AlternativaPremio Alternativa = AlternativaPremio.Nenhuma);
