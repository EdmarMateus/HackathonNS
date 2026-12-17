using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Um ficheiro guardado (em quarentena: ainda não lido). Identificado pelo hash; o nome nunca é caminho.</summary>
public record FicheiroGuardado(string Hash, string Nome, long TamanhoBytes, TipoConteudo Tipo, UsoPermitido UsoPermitido, bool Novo);

/// <summary>
/// Armazenamento dos ficheiros recebidos, fora de qualquer pasta pública (na base de dados: o disco do Render apaga-se ao
/// adormecer). Recebe em streaming para um temporário enquanto calcula o hash e conta os bytes; só depois verifica o tipo
/// pelo conteúdo e grava.
/// </summary>
public interface IArmazenamentoFicheiros
{
    Task<FicheiroGuardado> GuardarAsync(Stream conteudo, string nome, string contrato, UsoPermitido uso,
        IReadOnlyCollection<TipoConteudo> aceites, CancellationToken ct);
    /// <summary>Lê o original em streaming (o chamador fecha o stream).</summary>
    Task<Stream> AbrirAsync(string hash, CancellationToken ct);
    Task<FicheiroGuardado?> ObterAsync(string hash, CancellationToken ct);
    Task<bool> AlterarUsoAsync(string hash, UsoPermitido uso, CancellationToken ct);
}

/// <param name="Ficheiro">Nome do CSV (ou da entrada do zip).</param>
/// <param name="Erros">Até 20 exemplos "linha N: campo: CODIGO: mensagem". Com erros nada deste ficheiro foi gravado.</param>
public record ResultadoFicheiroMassa(string Ficheiro, int Lidas, int Gravadas, int JaExistentes, int EmFalta, int LocaisCriados,
    int TotalErros, IReadOnlyList<string> Erros, long Milissegundos);

public record ResultadoImportacaoMassa(string HashFicheiro, IReadOnlyList<ResultadoFicheiroMassa> Ficheiros,
    IReadOnlyList<Guid> FontesAfectadas, string Metodo)
{
    public int Gravadas => Ficheiros.Sum(f => f.Gravadas);
    public bool TemErros => Ficheiros.Any(f => f.TotalErros > 0);
}

/// <summary>
/// Importação em massa do canónico observacao_v1: leitura em streaming, COPY binário para staging e INSERT … ON CONFLICT
/// DO NOTHING, numa transacção por ficheiro (tudo ou nada por ficheiro). Idempotente.
/// </summary>
public interface IImportadorObservacoesMassa
{
    Task<ResultadoImportacaoMassa> ImportarAsync(string hashFicheiro, string nomeFicheiro, IProgressoTrabalho progresso, CancellationToken ct);
}

/// <summary>Observação reduzida ao necessário para agregar (projecção, sem a entidade inteira).</summary>
public record ObservacaoLeve(Guid FonteDadosId, Guid LocalObservacaoId, Guid VersaoId, DateOnly Inicio, DateOnly Fim,
    Granularidade Granularidade, decimal? Milimetros, DateTime IngeridaEm, QualidadeObservacao Qualidade = QualidadeObservacao.Actualizado,
    EstadoQualidadeObservacao EstadoQualidade = EstadoQualidadeObservacao.Valida);

/// <summary>Leitura e escrita das tabelas pré-calculadas (pêntadas e climatologia).</summary>
public interface IRepositorioVolume
{
    Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComObservacoesAsync(Guid? fonteId, Guid? localId, CancellationToken ct);
    Task<IReadOnlyList<ObservacaoLeve>> ObservacoesAsync(Guid localId, Guid fonteId, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, EstadoVersao>> EstadosVersoesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    /// <summary>Apaga e volta a escrever as pêntadas do par (numa transacção): uma observação revertida desaparece daqui também.</summary>
    Task SubstituirAcumuladosAsync(Guid localId, Guid fonteId, IReadOnlyList<AcumuladoPentada> linhas, CancellationToken ct);
    Task<IReadOnlyList<AcumuladoPentada>> AcumuladosAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, CancellationToken ct);
    Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComAcumuladosAsync(Guid? fonteId, Guid? localId, CancellationToken ct);
    Task SubstituirClimatologiaAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, IReadOnlyList<ClimatologiaPentada> linhas, CancellationToken ct);
    Task<IReadOnlyList<ClimatologiaPentada>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct);
}

/// <summary>Linha de exportação (projecção). Só observações de ficheiros com uso Livre.</summary>
public record LinhaExportacao(string FonteCodigo, string Versao, string LocalCodigo, string LocalTipo, double Latitude, double Longitude,
    DateOnly Inicio, DateOnly Fim, Granularidade Granularidade, decimal? Milimetros, QualidadeObservacao Qualidade, string HashOrigem);

/// <summary>Consultas de leitura com projecções (nunca entidades inteiras).</summary>
public interface IConsultasVolume
{
    Task<IReadOnlyList<ObservacaoLeve>> JanelaAsync(Guid localId, Guid? fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<IReadOnlyList<ObservacaoLeve>> MapaAsync(Guid fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    IAsyncEnumerable<LinhaExportacao> ExportarAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<int> ContarRestritasAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
