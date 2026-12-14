using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Tests;

/// <summary>Repositórios em memória para as fontes e observações de chuva.</summary>
public class FontesObservacoesFalsos :
    IFonteDadosRepository, IVersaoConjuntoDadosRepository, ILocalObservacaoRepository,
    IObservacaoPrecipitacaoRepository, IAtribuicaoFonteRepository, IFicheiroRecebidoRepository
{
    public List<FonteDados> Fontes { get; } = [];
    public List<VersaoConjuntoDados> Versoes { get; } = [];
    public List<LocalObservacao> Locais { get; } = [];
    public List<ObservacaoPrecipitacao> Observacoes { get; } = [];
    public List<AtribuicaoFonte> Atribuicoes { get; } = [];
    public List<FicheiroRecebido> Ficheiros { get; } = [];

    public static FontesObservacoesFalsos ComDados()
    {
        var f = new FontesObservacoesFalsos();
        f.Fontes.Add(new FonteDados { Codigo = "CHIRPS", Nome = "CHIRPS v3", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Principal, Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria });
        f.Fontes.Add(new FonteDados { Codigo = "PENTADAS", Nome = "Fonte em pêntadas", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao, Estado = EstadoFonte.Sombra, Activa = true, ResolucaoTemporal = Granularidade.Pentada });
        f.Locais.Add(new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925 });
        f.Locais.Add(new LocalObservacao { Codigo = "INAMET-HUAMBO", Tipo = TipoLocalObservacao.Estacao, Latitude = -12.7761, Longitude = 15.7392 });
        return f;
    }

    Task<IReadOnlyList<FonteDados>> IFonteDadosRepository.ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<FonteDados>>(Fontes.ToList());
    Task<FonteDados?> IFonteDadosRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Fontes.FirstOrDefault(f => f.Id == id));
    public Task<FonteDados?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Fontes.FirstOrDefault(f => f.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)));

    public Task<VersaoConjuntoDados?> GetAsync(Guid fonteDadosId, string versao, CancellationToken ct) =>
        Task.FromResult(Versoes.FirstOrDefault(v => v.FonteDadosId == fonteDadosId && v.Versao == versao));
    public Task<IReadOnlyList<VersaoConjuntoDados>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<VersaoConjuntoDados>>(Versoes.Where(v => ids.Contains(v.Id)).ToList());
    public Task AddAsync(VersaoConjuntoDados versao, CancellationToken ct) { Versoes.Add(versao); return Task.CompletedTask; }

    Task<LocalObservacao?> ILocalObservacaoRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Locais.FirstOrDefault(l => l.Id == id));
    Task<LocalObservacao?> ILocalObservacaoRepository.GetByCodigoAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Locais.FirstOrDefault(l => l.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)));

    public Task<ObservacaoPrecipitacao?> GetAsync(Guid versaoId, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult(Observacoes.FirstOrDefault(o => o.VersaoId == versaoId && o.LocalObservacaoId == localId && o.Inicio == inicio && o.Fim == fim));
    Task<IReadOnlyList<ObservacaoPrecipitacao>> IObservacaoPrecipitacaoRepository.ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoPrecipitacao>>(Observacoes.Where(o => o.LocalObservacaoId == localId && o.Inicio <= fim && o.Fim >= inicio).OrderBy(o => o.Inicio).ToList());
    public Task AddAsync(ObservacaoPrecipitacao observacao, CancellationToken ct) { Observacoes.Add(observacao); return Task.CompletedTask; }

    Task<IReadOnlyList<AtribuicaoFonte>> IAtribuicaoFonteRepository.ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AtribuicaoFonte>>(Atribuicoes.ToList());

    public Task<bool> ExistsByHashAsync(string hash, CancellationToken ct) => Task.FromResult(Ficheiros.Any(f => f.Hash == hash));
    public Task AddAsync(FicheiroRecebido ficheiro, CancellationToken ct) { Ficheiros.Add(ficheiro); return Task.CompletedTask; }
}
