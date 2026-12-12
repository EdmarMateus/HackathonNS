using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Tests;

/// <summary>Repositórios e serviços falsos, em memória, para testar serviços sem BD.</summary>
public class ActorFalso(PerfilActor perfil = PerfilActor.FuncionarioNossa, string nome = "Ana Funcionária") : IActorContext
{
    public PerfilActor Perfil { get; } = perfil;
    public string Nome { get; } = nome;
}

public class UnitOfWorkFalso : IUnitOfWork
{
    public int Gravacoes { get; private set; }
    public List<int> GravacoesPorTransaccao { get; } = [];
    public Func<Task>? AntesDeGravar { get; set; }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (AntesDeGravar is not null) await AntesDeGravar();
        Gravacoes++;
        return 1;
    }

    public async Task ExecutarEmTransacaoAsync(Func<Task> accao, CancellationToken ct = default)
    {
        var antes = Gravacoes;
        await accao();
        GravacoesPorTransaccao.Add(Gravacoes - antes);
    }
}

public class AuditoriaFalsa : IAuditoriaService
{
    public List<(string Accao, string Entidade, Guid? Id, string Detalhe, bool Sistema)> Registos { get; } = [];

    public Task RegistarAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct)
    { Registos.Add((accao, entidade, entidadeId, detalhe, false)); return Task.CompletedTask; }

    public Task RegistarSistemaAsync(string accao, string entidade, Guid? entidadeId, string detalhe, CancellationToken ct)
    { Registos.Add((accao, entidade, entidadeId, detalhe, true)); return Task.CompletedTask; }

    public Task<IReadOnlyList<RegistoAuditoriaResponse>> ListAsync(string? entidade, string? actor, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RegistoAuditoriaResponse>>([]);
}

public class ProdutoRepositorioFalso : IProdutoSeguroRepository
{
    public List<ProdutoSeguro> Produtos { get; } = [];
    public Dictionary<Guid, int> ApolicesActivas { get; } = [];

    public Task<IReadOnlyList<ProdutoSeguro>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ProdutoSeguro>>(Produtos.ToList());
    public Task<ProdutoSeguro?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Produtos.FirstOrDefault(p => p.Id == id));
    public Task<ProdutoSeguro?> GetActiveByCulturaAsync(Cultura cultura, CancellationToken ct) =>
        Task.FromResult(Produtos.FirstOrDefault(p => p.Cultura == cultura && p.Activo));
    public Task<ProdutoSeguro?> GetForUpdateAsync(Guid id, CancellationToken ct) => GetByIdAsync(id, ct);
    public Task<IReadOnlyList<ProdutoSeguro>> ListVersoesAsync(Guid raizId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ProdutoSeguro>>(Produtos.Where(p => p.RaizId == raizId).OrderByDescending(p => p.Versao).ToList());
    public Task<IReadOnlyDictionary<Guid, int>> CountApolicesActivasAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(ApolicesActivas);
    public Task AddAsync(ProdutoSeguro produto, CancellationToken ct) { Produtos.Add(produto); return Task.CompletedTask; }
}

public class ApoliceRepositorioFalso : IApoliceRepository
{
    public List<Apolice> Apolices { get; } = [];
    public Dictionary<Guid, Guid> AgricultorPorApolice { get; } = [];
    public Dictionary<Guid, string> NomeAgricultor { get; } = [];

    public Task<Apolice?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Apolices.FirstOrDefault(a => a.Id == id));
    public Task<IReadOnlyList<Apolice>> ListAsync(Guid? agricultorId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Apolice>>(Apolices.ToList());
    public Task<IReadOnlyList<Apolice>> ListActivasByEstacaoAsync(Guid estacaoId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Apolice>>(Apolices.Where(a => a.EstacaoId == estacaoId && a.Estado == EstadoApolice.Activa).ToList());
    public Task<IReadOnlyList<Apolice>> ListActivasByProvinciaAsync(Provincia provincia, CancellationToken ct) => Task.FromResult<IReadOnlyList<Apolice>>([]);
    public Task<IReadOnlyDictionary<EstadoApolice, int>> CountByEstadoAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<EstadoApolice, int>>(Apolices.GroupBy(a => a.Estado).ToDictionary(g => g.Key, g => g.Count()));
    public Task<IReadOnlyList<(Apolice Apolice, string Agricultor)>> ListAvaliaveisByProdutosAsync(IReadOnlyCollection<Guid> produtoIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<(Apolice, string)>>(Apolices
            .Where(a => a.ProdutoId is { } p && produtoIds.Contains(p) && a.Estado is EstadoApolice.Activa or EstadoApolice.Encerrada)
            .Select(a => (a, NomeAgricultor.GetValueOrDefault(a.Id, "Agricultor"))).ToList());
    public Task<Guid?> GetAgricultorIdAsync(Guid apoliceId, CancellationToken ct) =>
        Task.FromResult(AgricultorPorApolice.TryGetValue(apoliceId, out var id) ? id : (Guid?)null);
    public Task AddAsync(Apolice apolice, CancellationToken ct) { Apolices.Add(apolice); return Task.CompletedTask; }
}

public class ObservacaoRepositorioFalso : IObservacaoChuvaRepository
{
    public List<ObservacaoChuva> Observacoes { get; } = [];

    public Task<ObservacaoChuva?> GetAsync(Guid estacaoId, DateOnly data, CancellationToken ct) =>
        Task.FromResult(Observacoes.FirstOrDefault(o => o.EstacaoId == estacaoId && o.Data == data));
    public Task<IReadOnlyList<ObservacaoChuva>> ListAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoChuva>>(Observacoes.Where(o => o.EstacaoId == estacaoId && o.Data >= de && o.Data <= ate).ToList());
    public Task AddAsync(ObservacaoChuva observacao, CancellationToken ct) { Observacoes.Add(observacao); return Task.CompletedTask; }
    public Task<int> DeleteSimuladasAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        Task.FromResult(Observacoes.RemoveAll(o => o.EstacaoId == estacaoId && o.Data >= de && o.Data <= ate && o.Fonte == FonteDados.Simulada));
}

public class IndemnizacaoRepositorioFalso(ApoliceRepositorioFalso apolices) : IIndemnizacaoRepository
{
    public List<Indemnizacao> Indemnizacoes { get; } = [];

    public Task<Indemnizacao?> GetByApoliceAsync(Guid apoliceId, CancellationToken ct) => Task.FromResult(Indemnizacoes.FirstOrDefault(i => i.ApoliceId == apoliceId));
    public Task<IReadOnlyList<(Indemnizacao Indemnizacao, string NumeroApolice)>> ListRecentesAsync(int limite, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<(Indemnizacao, string)>>([]);
    public Task<IReadOnlyDictionary<EstadoIndemnizacao, decimal>> SumByEstadoAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<EstadoIndemnizacao, decimal>>(new Dictionary<EstadoIndemnizacao, decimal>());
    public Task<Indemnizacao?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Indemnizacoes.FirstOrDefault(i => i.Id == id));
    public Task<IReadOnlyList<IndemnizacaoResumo>> ListAsync(EstadoIndemnizacao? estado, Guid? apoliceId, Guid? agricultorId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<IndemnizacaoResumo>>(Indemnizacoes
            .Where(i => (estado is null || i.Estado == estado) && (apoliceId is null || i.ApoliceId == apoliceId))
            .Select(i =>
            {
                var a = apolices.Apolices.First(x => x.Id == i.ApoliceId);
                var ag = apolices.AgricultorPorApolice.GetValueOrDefault(a.Id);
                return new IndemnizacaoResumo(i, a.Id, a.Numero, ag, "Agricultor");
            }).ToList());
    public Task AddAsync(Indemnizacao indemnizacao, CancellationToken ct) { Indemnizacoes.Add(indemnizacao); return Task.CompletedTask; }
}

public class NotificacaoFalsa : INotificacaoService
{
    public List<(Guid? AgricultorId, Guid? ApoliceId, TipoNotificacao Tipo, string Titulo, string Mensagem)> Enviadas { get; } = [];

    public Task<IReadOnlyList<NotificacaoResponse>> ListAsync(Guid agricultorId, DateTime? desde, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<NotificacaoResponse>>([]);
    public Task<NotificacaoResponse> MarcarLidaAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct)
    { Enviadas.Add((null, apolice.Id, tipo, titulo, mensagem)); return Task.FromResult(true); }
    public Task<bool> NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, DateTime? criadaEm, CancellationToken ct) =>
        NotificarAsync(apolice, tipo, titulo, mensagem, ct);
    public Task NotificarAgricultorAsync(Guid agricultorId, Guid? apoliceId, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct)
    { Enviadas.Add((agricultorId, apoliceId, tipo, titulo, mensagem)); return Task.CompletedTask; }
}

public class CasoRegistoFalso : ICasoRegisto
{
    public List<(Guid ApoliceId, TipoCaso? Tipo, string Texto, EstadoCaso? Estado)> Anotacoes { get; } = [];
    public List<Caso> Abertos { get; } = [];

    public Task<Caso> AbrirAsync(Guid agricultorId, Guid? apoliceId, TipoCaso tipo, PrioridadeCaso prioridade, OrigemCaso origem,
        string assunto, string descricao, string autor, PerfilActor perfil, CancellationToken ct)
    {
        var caso = new Caso { AgricultorId = agricultorId, ApoliceId = apoliceId, Tipo = tipo, Prioridade = prioridade, Origem = origem, Assunto = assunto };
        Abertos.Add(caso);
        return Task.FromResult(caso);
    }
    public async Task<Caso?> AbrirAutomaticoAsync(Apolice apolice, TipoCaso tipo, PrioridadeCaso prioridade, string assunto, string descricao, CancellationToken ct) =>
        Abertos.Any(c => c.ApoliceId == apolice.Id && c.Tipo == tipo) ? null
            : await AbrirAsync(Guid.Empty, apolice.Id, tipo, prioridade, OrigemCaso.Sistema, assunto, descricao, "Motor", PerfilActor.Sistema, ct);
    public Task AdicionarEventoAsync(Caso caso, string autor, PerfilActor perfil, TipoEventoCaso tipo, string texto, bool visivelAgricultor, CancellationToken ct) =>
        Task.CompletedTask;
    public Task AnotarCasosDaApoliceAsync(Guid apoliceId, TipoCaso? tipo, string texto, bool visivelAgricultor, EstadoCaso? novoEstado, CancellationToken ct)
    { Anotacoes.Add((apoliceId, tipo, texto, novoEstado)); return Task.CompletedTask; }
}

/// <summary>Produto de milho igual ao dos dados de referência.</summary>
public static class Fixtures
{
    public static ProdutoSeguro Milho(int versao = 1, bool activo = true, Guid? raiz = null) => new()
    {
        Nome = versao == 1 ? "Seguro Milho Sequeiro" : $"Seguro Milho Sequeiro · v{versao}",
        Cultura = Cultura.Milho,
        TaxaPremio = 0.042m,
        MargemPercentual = 0.28m,
        ImpostoPercentual = 0.03m,
        CapitalPorHectare = 250_000m,
        PrazoAdesaoDiasAposSementeira = 15,
        Activo = activo,
        Versao = versao,
        ProdutoRaizId = raiz,
        Fases =
        [
            new FaseCobertura { Nome = "Fase 1 · Estabelecimento", DiaInicio = 0, DiaFim = 29, PesoCapital = 0.40m, GatilhoMm = 60m, SaidaMm = 20m },
            new FaseCobertura { Nome = "Fase 2 · Floração", DiaInicio = 30, DiaFim = 59, PesoCapital = 0.60m, GatilhoMm = 90m, SaidaMm = 30m }
        ]
    };
}
