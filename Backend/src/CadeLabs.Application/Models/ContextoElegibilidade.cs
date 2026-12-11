using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <summary>Dados já carregados de que as regras de elegibilidade precisam (sem acesso à BD).</summary>
public record ContextoElegibilidade(
    Cultura Cultura,
    Provincia Provincia,
    ProdutoSeguro? Produto,
    EstacaoMeteorologica? Estacao,
    DateOnly DataSementeira,
    DateOnly DataAdesao,
    decimal? Capital);
