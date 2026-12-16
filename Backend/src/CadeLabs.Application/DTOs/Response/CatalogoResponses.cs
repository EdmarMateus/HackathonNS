namespace CadeLabs.Application.DTOs.Response;

/// <summary>Um valor de um enum para o front: código aceite pela API, rótulo, descrição curta, token de cor e ordem de exibição.</summary>
/// <param name="CorToken">sucesso | aviso | erro | info | neutro, ou o token próprio do enum (ex.: cobertura sem_dados … calibrada).</param>
public record ItemCatalogoResponse(string Codigo, string Rotulo, string Descricao, string CorToken, int Ordem);

/// <summary>GET /catalogos: todos os enums do domínio (chave = nome do enum em camelCase, ex.: "estadoProposta").</summary>
public record CatalogosResponse(string Versao, IReadOnlyDictionary<string, IReadOnlyList<ItemCatalogoResponse>> Catalogos);
