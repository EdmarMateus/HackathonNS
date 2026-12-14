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
        f.Fontes.Add(new FonteDados { Codigo = "CHIRPS", Nome = "CHIRPS v3", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Principal, Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro" });
        f.Fontes.Add(new FonteDados { Codigo = "PENTADAS", Nome = "Fonte em pêntadas", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao, Estado = EstadoFonte.Sombra, Activa = true, ResolucaoTemporal = Granularidade.Pentada, TipoAdapter = "ImportadorFicheiro" });
        f.Locais.Add(new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925, Regiao = RegiaoClimatica.CentroSul });
        f.Locais.Add(new LocalObservacao { Codigo = "INAMET-HUAMBO", Tipo = TipoLocalObservacao.Estacao, Latitude = -12.7761, Longitude = 15.7392, Regiao = RegiaoClimatica.CentroSul });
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
    public Task<IReadOnlyList<LocalObservacao>> ListByRegiaoAsync(RegiaoClimatica regiao, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LocalObservacao>>(Locais.Where(l => l.Regiao == regiao).OrderBy(l => l.Codigo).ToList());
    public Task AddAsync(LocalObservacao local, CancellationToken ct) { Locais.Add(local); return Task.CompletedTask; }

    public Task<ObservacaoPrecipitacao?> GetAsync(Guid versaoId, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult(Observacoes.FirstOrDefault(o => o.VersaoId == versaoId && o.LocalObservacaoId == localId && o.Inicio == inicio && o.Fim == fim));
    Task<IReadOnlyList<ObservacaoPrecipitacao>> IObservacaoPrecipitacaoRepository.ListAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoPrecipitacao>>(Observacoes.Where(o => o.LocalObservacaoId == localId && o.Inicio <= fim && o.Fim >= inicio).OrderBy(o => o.Inicio).ToList());
    Task<IReadOnlyList<ObservacaoPrecipitacao>> IObservacaoPrecipitacaoRepository.ListAsync(IReadOnlyCollection<Guid> fonteIds,
        IReadOnlyCollection<Guid> localIds, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoPrecipitacao>>(Observacoes
            .Where(o => fonteIds.Contains(o.FonteDadosId) && localIds.Contains(o.LocalObservacaoId) && o.Inicio <= fim && o.Fim >= inicio)
            .OrderBy(o => o.Inicio).ToList());
    public Task AddAsync(ObservacaoPrecipitacao observacao, CancellationToken ct) { Observacoes.Add(observacao); return Task.CompletedTask; }

    // Cópias, como o AsNoTracking do repositório real: só a entidade de GetByIdAsync muda a lista.
    Task<IReadOnlyList<AtribuicaoFonte>> IAtribuicaoFonteRepository.ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AtribuicaoFonte>>(Atribuicoes.Select(a => new AtribuicaoFonte
        {
            Id = a.Id, Provincia = a.Provincia, RegiaoClimatica = a.RegiaoClimatica, FonteDadosId = a.FonteDadosId,
            Papel = a.Papel, Prioridade = a.Prioridade, RegiaoValidada = a.RegiaoValidada
        }).ToList());
    Task<AtribuicaoFonte?> IAtribuicaoFonteRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Atribuicoes.FirstOrDefault(a => a.Id == id));
    public Task<bool> ExistsAsync(Provincia provincia, Guid fonteDadosId, PapelFonte papel, CancellationToken ct) =>
        Task.FromResult(Atribuicoes.Any(a => a.Provincia == provincia && a.FonteDadosId == fonteDadosId && a.Papel == papel));

    public Task<bool> ExistsByHashAsync(string hash, CancellationToken ct) => Task.FromResult(Ficheiros.Any(f => f.Hash == hash));
    public Task AddAsync(FicheiroRecebido ficheiro, CancellationToken ct) { Ficheiros.Add(ficheiro); return Task.CompletedTask; }
}
