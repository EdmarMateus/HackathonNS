using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <summary>Dados já carregados de que as regras de elegibilidade precisam (sem acesso à BD).</summary>
/// <param name="DataAdesao">Opcional: por omissão é "hoje" em Luanda (IClock).</param>
/// <param name="Estacao">Campo antigo: basta haver estação OU <paramref name="Fonte"/> para haver fonte de chuva.</param>
/// <param name="Fonte">Fonte de chuva escolhida (estação dentro do raio ou célula da grelha). Nula = sem fonte.</param>
/// <param name="Regiao">Região climática da fonte. Nula = regra da época chuvosa não se aplica.</param>
/// <param name="ToleranciaEpocaDias">Dias aceites antes do início e depois do fim da época chuvosa.</param>
public record ContextoElegibilidade(
    Cultura Cultura,
    Provincia Provincia,
    ProdutoSeguro? Produto,
    EstacaoMeteorologica? Estacao,
    DateOnly DataSementeira,
    decimal? Capital,
    DateOnly? DataAdesao = null,
    FonteChuva? Fonte = null,
    RegiaoChuva? Regiao = null,
    int ToleranciaEpocaDias = 15);
