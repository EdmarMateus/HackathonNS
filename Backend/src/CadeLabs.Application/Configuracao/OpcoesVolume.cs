using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Configuracao;

/// <summary>Secção "Trabalhos" do appsettings. Os valores por defeito arrancam sem configuração.</summary>
public class OpcoesTrabalhos
{
    /// <summary>Liga o worker. Desligado: os trabalhos ficam Pendentes até haver um worker.</summary>
    public bool WorkerActivo { get; set; } = true;
    /// <summary>Trabalhos a correr ao mesmo tempo neste processo (o plano gratuito tem pouca CPU e memória).</summary>
    public int Concorrencia { get; set; } = 2;
    public int IntervaloSondagemSegundos { get; set; } = 2;
    public int MaxTentativas { get; set; } = 3;
    /// <summary>Espera antes da nova tentativa n: EsperaBaseSegundos × 2^(n−1), até EsperaMaximaSegundos.</summary>
    public int EsperaBaseSegundos { get; set; } = 15;
    public int EsperaMaximaSegundos { get; set; } = 900;
    /// <summary>
    /// Posse de um trabalho em curso, renovada por batimento a cada terço deste prazo. Se o processo morrer (ou o Render o
    /// adormecer), passado este prazo outro arranque retoma o trabalho.
    /// </summary>
    public int PosseSegundos { get; set; } = 90;
    /// <summary>Tempo limite por tentativa (segundos): passado ele, a tentativa é cancelada e conta como falhada.</summary>
    public int TempoLimiteSegundos { get; set; } = 1800;
    public Dictionary<TipoTrabalho, int> TempoLimiteSegundosPorTipo { get; set; } = [];

    public TimeSpan TempoLimite(TipoTrabalho tipo) =>
        TimeSpan.FromSeconds(TempoLimiteSegundosPorTipo.TryGetValue(tipo, out var s) && s > 0 ? s : TempoLimiteSegundos);
}

/// <summary>Secção "Uploads". Limites de tamanho, zip e pedidos.</summary>
public class OpcoesUploads
{
    public long MaxBytes { get; set; } = 100L * 1024 * 1024;
    public int MaxFicheirosZip { get; set; } = 200;
    /// <summary>Soma do que se lê ao descomprimir (contado ao ler, nunca pelo que o zip declara).</summary>
    public long MaxBytesDescomprimidos { get; set; } = 1024L * 1024 * 1024;
    /// <summary>Razão máxima descomprimido/comprimido por entrada (zip bomb).</summary>
    public int MaxRazaoCompressao { get; set; } = 100;
    public int MaxComprimentoNome { get; set; } = 120;
    /// <summary>Uso de um ficheiro quando quem o envia não diz nada: na dúvida, não sai em exportações.</summary>
    public UsoPermitido UsoPermitidoPorDefeito { get; set; } = UsoPermitido.Restrito;
    /// <summary>Pedidos de upload por minuto, por actor e IP.</summary>
    public int PedidosPorMinuto { get; set; } = 20;
}

/// <summary>Secção "Climatologia". Janela da normal e estatísticas a guardar.</summary>
public class OpcoesClimatologia
{
    public int AnoInicio { get; set; } = 1991;
    public int AnoFim { get; set; } = 2020;
    /// <summary>Mínimo de anos com a pêntada completa para haver climatologia (regra dos 80% da OMM para 30 anos: 24).</summary>
    public int MinimoAnos { get; set; } = 24;
    public int[] Percentis { get; set; } = [10, 20, 33, 50, 67, 80, 90];
}

/// <summary>Secção "Consultas". Cache curta e paginação.</summary>
public class OpcoesConsultas
{
    public int CacheSegundos { get; set; } = 60;
    public int LimitePaginaPorDefeito { get; set; } = 50;
    public int LimitePaginaMaximo { get; set; } = 500;
    public int MaxDiasJanela { get; set; } = 366;
}
