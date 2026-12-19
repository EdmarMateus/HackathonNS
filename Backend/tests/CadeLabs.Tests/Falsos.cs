using CadeLabs.Application.Calculators;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence.Seed;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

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
    public Task<ProdutoSeguro?> GetActiveByCulturaRegiaoAsync(Cultura cultura, string? regiaoCodigo, CancellationToken ct) =>
        Task.FromResult(Produtos.Where(p => p.Cultura == cultura && p.Activo && (p.RegiaoCodigo == (regiaoCodigo ?? "") || p.RegiaoCodigo == ""))
            .OrderByDescending(p => p.RegiaoCodigo != "").FirstOrDefault());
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
        Task.FromResult<IReadOnlyList<ObservacaoChuva>>(Observacoes.Where(o => o.EstacaoId == estacaoId && o.Data >= de && o.Data <= ate && !o.EmQuarentena).ToList());
    public Task<IReadOnlyList<ObservacaoChuva>> ListQuarentenaAsync(Guid? estacaoId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ObservacaoChuva>>(Observacoes.Where(o => o.EmQuarentena && (estacaoId is null || o.EstacaoId == estacaoId)).ToList());
    public Task<ObservacaoChuva?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Observacoes.FirstOrDefault(o => o.Id == id));
    public void Remove(ObservacaoChuva observacao) => Observacoes.Remove(observacao);
    public Task AddAsync(ObservacaoChuva observacao, CancellationToken ct) { Observacoes.Add(observacao); return Task.CompletedTask; }
    public Task<ObservacaoChuva?> GetByIdExternoAsync(OrigemDados fonte, string idExterno, CancellationToken ct) =>
        Task.FromResult(Observacoes.FirstOrDefault(o => o.Fonte == fonte && o.IdExterno == idExterno));
    public Task<int> DeleteSimuladasAsync(Guid estacaoId, DateOnly de, DateOnly ate, CancellationToken ct) =>
        Task.FromResult(Observacoes.RemoveAll(o => o.EstacaoId == estacaoId && o.Data >= de && o.Data <= ate && o.Fonte == OrigemDados.Simulada));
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
    public List<(Guid ApoliceId, string Texto, string Motivo)> EvidenciasGgpen { get; } = [];
    public Task<int> JuntarEvidenciaGgpenAsync(Guid apoliceId, string texto, string motivoPrioridade, CancellationToken ct)
    { EvidenciasGgpen.Add((apoliceId, texto, motivoPrioridade)); return Task.FromResult(1); }
    public Task AnotarCasosDaApoliceAsync(Guid apoliceId, TipoCaso? tipo, string texto, bool visivelAgricultor, EstadoCaso? novoEstado, CancellationToken ct)
    { Anotacoes.Add((apoliceId, tipo, texto, novoEstado)); return Task.CompletedTask; }
}

/// <summary>Produto, parâmetros e condições iguais aos dos dados de referência.</summary>
public static class Fixtures
{
    public static readonly DateOnly PeriodoInicio = new(2026, 11, 1), PeriodoFim = new(2027, 3, 31);

    public static ProdutoSeguro Milho(int versao = 1, bool activo = true, Guid? raiz = null) => new()
    {
        Nome = versao == 1 ? "Seguro Milho Sequeiro" : $"Seguro Milho Sequeiro · v{versao}", Cultura = Cultura.Milho, Activo = activo, Versao = versao, ProdutoRaizId = raiz
    };

    public static FontesObservacoesFalsos Parametros()
    {
        var r = new FontesObservacoesFalsos();
        r.Parametros.AddRange(ParametrosActuariaisSeed.Iniciais);
        r.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo);
        r.Parametros.AddRange(ParametrosActuariaisSeed.AnexoA);
        return r;
    }

    public static Task<RegrasSeguro> RegrasAsync() => RegrasSeguro.LerAsync(Parametros(), new DateOnly(2026, 12, 16), default);

    /// <summary>Tabela de A.5.</summary>
    public static readonly TabelaIndice Tabela = new(
    [
        new(TipoEventoIndice.Seca, 1, 75m, 25m), new(TipoEventoIndice.Seca, 2, 60m, 50m), new(TipoEventoIndice.Seca, 3, 45m, 100m),
        new(TipoEventoIndice.Excesso, 1, 140m, 25m), new(TipoEventoIndice.Excesso, 2, 160m, 50m), new(TipoEventoIndice.Excesso, 3, 180m, 100m)
    ]);

    public static readonly RegrasPremio RegrasPremio = new(0.30m, 10m, 10m, 5m, 0m, 12m, 5_000m);

    public static CondicoesApolice Condicoes(decimal capital = 500_000m, decimal normal = 600m, Guid? parcela = null, ProdutoSeguro? produto = null) => new(
        new(Guid.NewGuid(), "Ana", "000"), new(parcela ?? Guid.NewGuid(), "P", "F", Provincia.Huila, -14.12, 16.43, "{}", 2m, 2m, 2m, "CHIRPS:-14.125:16.425"),
        Cultura.Milho, "2026/2027", PeriodoInicio, PeriodoFim,
        new(TipoFonteChuva.ChirpsGrade, "CHIRPS:-14.125:16.425", "Célula", null, Provincia.Huila, -14.125, 16.425, 0.5, null, false, "teste"),
        normal, "média 1991–2020", CondicoesApolice.LimitesDe(Tabela, normal, capital), AlternativaPremio.Nenhuma, capital, "teste",
        PremioCalculator.Calcular(capital, 0.0417m, 0.1133m, RegrasPremio), 0.0417m, 0.1133m, 0.1333m, "CHIRPS", "indisponível", EstadoConfirmacao.Indisponivel,
        ["contingência"], new(produto?.Id ?? Guid.NewGuid(), produto?.Versao ?? 1, "p-teste", "d-teste"));

    /// <summary>Apólice activa com as condições do Anexo A.</summary>
    public static Apolice Apolice(decimal capital = 500_000m, decimal normal = 600m, Guid? estacao = null, Guid? produto = null) => new()
    {
        Numero = "NS-2026-000123", Capital = capital, Estado = EstadoApolice.Activa, Cultura = Cultura.Milho, EstacaoId = estacao, ProdutoId = produto,
        DataSementeira = PeriodoInicio, PeriodoInicio = PeriodoInicio, PeriodoFim = PeriodoFim, NormalMm = normal, CondicoesJson = Condicoes(capital, normal).ToJson()
    };
}

public class EstacaoRepositorioFalso : IEstacaoMeteorologicaRepository
{
    public List<EstacaoMeteorologica> Estacoes { get; } = [];

    public Task<EstacaoMeteorologica?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Estacoes.FirstOrDefault(e => e.Id == id));
    public Task<EstacaoMeteorologica?> GetByNomeAsync(string nome, CancellationToken ct) => Task.FromResult(Estacoes.FirstOrDefault(e => e.Nome == nome));
    public Task<IReadOnlyList<EstacaoMeteorologica>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EstacaoMeteorologica>>(Estacoes.ToList());
    public Task<IReadOnlyList<EstacaoMeteorologica>> ListByProvinciaAsync(Provincia provincia, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EstacaoMeteorologica>>(Estacoes.Where(e => e.Provincia == provincia).ToList());
    public Task<EstacaoMeteorologica?> GetByCodigoAsync(string codigo, CancellationToken ct) => Task.FromResult(Estacoes.FirstOrDefault(e => e.Codigo == codigo));
    public Task<IReadOnlyList<EstacaoMeteorologica>> ListEstacoesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EstacaoMeteorologica>>(Estacoes.Where(e => e.Tipo == TipoFonteChuva.Estacao).ToList());
    public Task<EstacaoMeteorologica?> GetForUpdateByCodigoAsync(string codigo, CancellationToken ct) => GetByCodigoAsync(codigo, ct);
    public Task AddAsync(EstacaoMeteorologica estacao, CancellationToken ct) { Estacoes.Add(estacao); return Task.CompletedTask; }
}

public class FazendaRepositorioFalso : IFazendaRepository
{
    public List<Fazenda> Fazendas { get; } = [];
    public Task<Fazenda?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Fazendas.FirstOrDefault(f => f.Id == id));
    public Task<IReadOnlyList<Fazenda>> ListAsync(Guid? agricultorId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Fazenda>>(Fazendas.ToList());
    public Task<bool> ExistsByNomeAsync(Guid agricultorId, string nome, CancellationToken ct) => Task.FromResult(Fazendas.Any(f => f.AgricultorId == agricultorId && f.Nome == nome));
    public Task AddAsync(Fazenda fazenda, CancellationToken ct) { Fazendas.Add(fazenda); return Task.CompletedTask; }
}

public class ParcelaRepositorioFalso : IParcelaRepository
{
    public List<Parcela> Parcelas { get; } = [];
    public Task<Parcela?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Parcelas.FirstOrDefault(p => p.Id == id));
    public Task<IReadOnlyList<Parcela>> ListAsync(Guid? fazendaId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Parcela>>(Parcelas.Where(p => fazendaId is null || p.FazendaId == fazendaId).ToList());
    public Task<IReadOnlyList<Parcela>> ListByAgricultorAsync(Guid agricultorId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Parcela>>([]);
    public Task<bool> ExistsByNomeAsync(Guid fazendaId, string nome, CancellationToken ct) => Task.FromResult(Parcelas.Any(p => p.FazendaId == fazendaId && p.Nome == nome));
    public Task<decimal> SumAreaByFazendaAsync(Guid fazendaId, CancellationToken ct) => Task.FromResult(Parcelas.Where(p => p.FazendaId == fazendaId).Sum(p => p.AreaHectares));
    public Task AddAsync(Parcela parcela, CancellationToken ct) { Parcelas.Add(parcela); return Task.CompletedTask; }
}

public class ParcelaCulturaRepositorioFalso : IParcelaCulturaRepository
{
    public List<ParcelaCultura> Itens { get; } = [];
    public HashSet<Guid> ComApolice { get; } = [];
    public Task<ParcelaCultura?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Itens.FirstOrDefault(i => i.Id == id));
    public Task<IReadOnlyList<ParcelaCultura>> ListByParcelasAsync(IReadOnlyCollection<Guid> parcelaIds, string? campanha, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ParcelaCultura>>(Itens.Where(i => parcelaIds.Contains(i.ParcelaId) && (campanha is null || i.Campanha == campanha)).ToList());
    public Task<IReadOnlySet<Guid>> ComApoliceAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        Task.FromResult<IReadOnlySet<Guid>>(ids.Where(ComApolice.Contains).ToHashSet());
    public Task AddAsync(ParcelaCultura item, CancellationToken ct) { Itens.Add(item); return Task.CompletedTask; }
    public void Remove(ParcelaCultura item) => Itens.Remove(item);
}

/// <summary>Autorização por objecto sempre permitida (testes de regras que não são de acesso).</summary>
public class AcessoLivre : CadeLabs.Application.Seguranca.IAcessoDadosService
{
    public Task ExigirAsync(CadeLabs.Application.Seguranca.RecursoProtegido recurso, Guid id, CancellationToken ct) => Task.CompletedTask;
}
