namespace CadeLabs.Application.Configuracao;

/// <summary>Limites configuráveis (secção "Cobertura" do appsettings). Os valores por omissão são de exemplo.</summary>
public class OpcoesCobertura
{
    /// <summary>Área máxima aceite para uma fazenda ou parcela (contra erros de unidade).</summary>
    public decimal AreaMaximaHa { get; set; } = 100_000m;
    /// <summary>Culturas por parcela e campanha (consórcio).</summary>
    public int MaxCulturasPorParcela { get; set; } = 3;
    /// <summary>Culturas aceites nas parcelas (por omissão, as activas no catálogo).</summary>
    public IReadOnlyList<CadeLabs.Domain.Enums.Cultura> CulturasActivas { get; set; } = CadeLabs.Domain.Catalogos.CatalogoCulturas.Suportadas;
    /// <summary>Dias de tolerância antes do início e depois do fim da época chuvosa para aceitar a sementeira.</summary>
    public int ToleranciaEpocaDias { get; set; } = 15;
    /// <summary>Se falso, sem estação dentro do raio não há fonte de chuva (recusa).</summary>
    public bool GrelhaChirpsActiva { get; set; } = true;
    /// <summary>Resolução da grelha CHIRPS em graus (0,05° ≈ 5,5 km).</summary>
    public double ResolucaoGrelhaGraus { get; set; } = 0.05;
    /// <summary>Pasta dos ficheiros de referência (províncias e limites). Relativa: procura-se subindo a partir da aplicação.</summary>
    public string PastaDados { get; set; } = "dados";
}
