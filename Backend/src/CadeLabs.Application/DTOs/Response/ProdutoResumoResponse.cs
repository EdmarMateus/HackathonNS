namespace CadeLabs.Application.DTOs.Response;

public record ProdutoResumoResponse(Guid Id, string Nome, decimal TaxaPremio, decimal CapitalPorHectare);
