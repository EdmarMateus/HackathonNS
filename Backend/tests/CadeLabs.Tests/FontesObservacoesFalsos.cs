using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Tests;

/// <summary>Repositórios em memória para as fontes e observações de chuva.</summary>
public class FontesObservacoesFalsos :
    IFonteDadosRepository, IVersaoConjuntoDadosRepository, ILocalObservacaoRepository,
    IObservacaoPrecipitacaoRepository, IAtribuicaoFonteRepository, IFicheiroRecebidoRepository,
    ILoteImportacaoRepository, IMapeamentoFonteRepository, IParametroActuarialRepository, IMargemErroFonteRepository
{
    public List<LoteImportacao> Lotes { get; } = [];
    public List<MapeamentoFonte> Mapeamentos { get; } = [];
    public List<ParametroActuarial> Parametros { get; } = [];
    public List<ParametroActuarialVersao> VersoesParametros { get; } = [];
    public List<LigacaoParametro> Ligacoes { get; } = [];
    public List<MargemErroFonte> Margens { get; } = [];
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
            Papel = a.Papel, Prioridade = a.Prioridade, RegiaoValidada = a.RegiaoValidada, MargemErroFonteId = a.MargemErroFonteId
        }).ToList());
    Task<AtribuicaoFonte?> IAtribuicaoFonteRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Atribuicoes.FirstOrDefault(a => a.Id == id));
    public Task<bool> ExistsAsync(Provincia provincia, Guid fonteDadosId, PapelFonte papel, CancellationToken ct) =>
        Task.FromResult(Atribuicoes.Any(a => a.Provincia == provincia && a.FonteDadosId == fonteDadosId && a.Papel == papel));

    public Task<bool> ExistsByHashAsync(string hash, CancellationToken ct) => Task.FromResult(Ficheiros.Any(f => f.Hash == hash));
    public Task AddAsync(FicheiroRecebido ficheiro, CancellationToken ct) { Ficheiros.Add(ficheiro); return Task.CompletedTask; }

    public Task AddAsync(AtribuicaoFonte atribuicao, CancellationToken ct) { Atribuicoes.Add(atribuicao); return Task.CompletedTask; }
    public Task<FicheiroRecebido?> GetByHashAsync(string hash, CancellationToken ct) => Task.FromResult(Ficheiros.FirstOrDefault(f => f.Hash == hash));
    public Task AddAsync(FonteDados fonte, CancellationToken ct) { Fontes.Add(fonte); return Task.CompletedTask; }
    Task<IReadOnlyList<LocalObservacao>> ILocalObservacaoRepository.ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LocalObservacao>>(Locais.OrderBy(l => l.Codigo).ToList());
    public Task<int> CountByLoteAsync(Guid loteId, CancellationToken ct) => Task.FromResult(Observacoes.Count(o => o.LoteImportacaoId == loteId));
    public Task<int> RemoveByLoteAsync(Guid loteId, CancellationToken ct) => Task.FromResult(Observacoes.RemoveAll(o => o.LoteImportacaoId == loteId));
    public Task<int> MarcarZerosAsync(Guid loteId, IReadOnlyCollection<DateOnly> dias, QualidadeObservacao qualidade, CancellationToken ct)
    {
        var alvo = Observacoes.Where(o => o.LoteImportacaoId == loteId && o.Milimetros == 0m && dias.Contains(o.Inicio)).ToList();
        alvo.ForEach(o => o.Qualidade = qualidade);
        return Task.FromResult(alvo.Count);
    }

    Task<LoteImportacao?> ILoteImportacaoRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Lotes.FirstOrDefault(l => l.Id == id));
    public Task<LoteImportacao?> GetByFonteEHashAsync(Guid fonteDadosId, string hashSha256, CancellationToken ct) =>
        Task.FromResult(Lotes.FirstOrDefault(l => l.FonteDadosId == fonteDadosId && l.HashSha256 == hashSha256));
    Task<IReadOnlyList<LoteImportacao>> ILoteImportacaoRepository.ListAsync(Guid? fonteDadosId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LoteImportacao>>(Lotes.Where(l => fonteDadosId is null || l.FonteDadosId == fonteDadosId).ToList());
    public Task AddAsync(LoteImportacao lote, CancellationToken ct) { Lotes.Add(lote); return Task.CompletedTask; }

    Task<MapeamentoFonte?> IMapeamentoFonteRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Mapeamentos.FirstOrDefault(m => m.Id == id));
    public Task<int> UltimaVersaoAsync(Guid fonteDadosId, CancellationToken ct) =>
        Task.FromResult(Mapeamentos.Where(m => m.FonteDadosId == fonteDadosId).Select(m => m.Versao).DefaultIfEmpty(0).Max());
    Task<IReadOnlyList<MapeamentoFonte>> IMapeamentoFonteRepository.ListByFonteAsync(Guid fonteDadosId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MapeamentoFonte>>(Mapeamentos.Where(m => m.FonteDadosId == fonteDadosId).OrderBy(m => m.Versao).ToList());
    public Task AddAsync(MapeamentoFonte mapeamento, CancellationToken ct) { Mapeamentos.Add(mapeamento); return Task.CompletedTask; }

    Task<ParametroActuarial?> IParametroActuarialRepository.GetByCodigoAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Parametros.FirstOrDefault(x => x.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)));
    Task<IReadOnlyList<ParametroActuarial>> IParametroActuarialRepository.ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ParametroActuarial>>(Parametros.ToList());
    public Task AddAsync(ParametroActuarial parametro, CancellationToken ct) { Parametros.Add(parametro); return Task.CompletedTask; }
    public Task<IReadOnlyList<ParametroActuarialVersao>> ListVersoesAsync(string codigo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ParametroActuarialVersao>>(VersoesParametros.Where(v => v.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase)).OrderByDescending(v => v.Versao).ToList());
    public Task<ParametroActuarialVersao?> GetVersaoAsync(string codigo, int versao, CancellationToken ct) =>
        Task.FromResult(VersoesParametros.FirstOrDefault(v => v.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase) && v.Versao == versao));
    public Task AddVersaoAsync(ParametroActuarialVersao versao, CancellationToken ct) { VersoesParametros.Add(versao); return Task.CompletedTask; }
    public Task<IReadOnlyList<LigacaoParametro>> ListLigacoesAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LigacaoParametro>>(Ligacoes.Where(l => l.EntidadeTipo == tipo && l.EntidadeId == entidadeId).ToList());
    public Task AddLigacaoAsync(LigacaoParametro ligacao, CancellationToken ct) { Ligacoes.Add(ligacao); return Task.CompletedTask; }

    Task<MargemErroFonte?> IMargemErroFonteRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Margens.FirstOrDefault(m => m.Id == id));
    public Task<MargemErroFonte?> GetUltimaAsync(Guid fonteDadosId, RegiaoClimatica regiao, CancellationToken ct) =>
        Task.FromResult(Margens.LastOrDefault(m => m.FonteDadosId == fonteDadosId && m.Regiao == regiao));
    Task<IReadOnlyList<MargemErroFonte>> IMargemErroFonteRepository.ListByFonteAsync(Guid fonteDadosId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MargemErroFonte>>(Margens.Where(m => m.FonteDadosId == fonteDadosId).Reverse().ToList());
    public Task AddAsync(MargemErroFonte margem, CancellationToken ct) { Margens.Add(margem); return Task.CompletedTask; }
}
