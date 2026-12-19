using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Adapters;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Repositories;
using CadeLabs.Infrastructure.Persistence.Seed;
using CadeLabs.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = ConnectionStringResolver.Resolve(configuration);

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IAgricultorRepository, AgricultorRepository>();
        services.AddScoped<IFazendaRepository, FazendaRepository>();
        services.AddScoped<IParcelaRepository, ParcelaRepository>();
        services.AddScoped<IParcelaCulturaRepository, ParcelaCulturaRepository>();
        services.AddScoped<IProdutoSeguroRepository, ProdutoSeguroRepository>();
        services.AddScoped<IEstacaoMeteorologicaRepository, EstacaoMeteorologicaRepository>();
        services.AddScoped<IApoliceRepository, ApoliceRepository>();
        services.AddScoped<IPropostaRepository, PropostaRepository>();
        services.AddScoped<IEventoSinistroRepository, EventoSinistroRepository>();
        services.AddScoped<INotificacaoRepository, NotificacaoRepository>();
        services.AddScoped<INotificacaoEquipaRepository, NotificacaoEquipaRepository>();
        services.AddScoped<IObservacaoChuvaRepository, ObservacaoChuvaRepository>();
        services.AddScoped<IEventoRecebidoRepository, EventoRecebidoRepository>();
        services.AddScoped<IRiscoRepository, RiscoRepository>();
        services.AddSingleton<ICamadasPiloto, Geo.CamadasPiloto>();
        services.AddScoped<IIndemnizacaoRepository, IndemnizacaoRepository>();
        services.AddScoped<IDemoRepository, DemoRepository>();
        services.AddScoped<IDemoSessaoRepository, DemoSessaoRepository>();
        services.AddScoped<IRegistoAuditoriaRepository, RegistoAuditoriaRepository>();
        services.AddScoped<IEventoSegurancaRepository, EventoSegurancaRepository>();
        services.AddScoped<ICasoRepository, CasoRepository>();
        services.AddScoped<IIndicadoresRepository, IndicadoresRepository>();
        services.AddScoped<IFonteDadosRepository, FonteDadosRepository>();
        services.AddScoped<IVersaoConjuntoDadosRepository, VersaoConjuntoDadosRepository>();
        services.AddScoped<ILocalObservacaoRepository, LocalObservacaoRepository>();
        services.AddScoped<IObservacaoPrecipitacaoRepository, ObservacaoPrecipitacaoRepository>();
        services.AddScoped<IAtribuicaoFonteRepository, AtribuicaoFonteRepository>();
        services.AddScoped<IFicheiroRecebidoRepository, FicheiroRecebidoRepository>();
        services.AddScoped<IAdapterFactory, AdapterFactory>();
        services.AddScoped<ILoteImportacaoRepository, LoteImportacaoRepository>();
        services.AddScoped<ILotePacoteRepository, LotePacoteRepository>();
        services.AddScoped<IMapeamentoFonteRepository, MapeamentoFonteRepository>();
        services.AddScoped<IParametroActuarialRepository, ParametroActuarialRepository>();
        services.AddScoped<IMargemErroFonteRepository, MargemErroFonteRepository>();
        services.AddScoped<ICamadaGeograficaRepository, CamadaGeograficaRepository>();
        services.AddSingleton<IGeoService, Geo.GeoServicePlano>();
        // P1e: fila de trabalhos, pré-cálculos, consultas, ficheiros e importação em massa.
        services.AddScoped<ITrabalhoRepository, TrabalhoRepository>();
        services.AddScoped<ISegredoSistemaRepository, SegredoSistemaRepository>();
        services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
        services.AddScoped<IMissaoRepository, MissaoRepository>();
        services.AddSingleton<ContadoresReferenciaMemoria>();
        services.AddScoped<IGeradorReferencias, GeradorReferencias>();
        services.AddScoped<IDadosQualidadeRepository, DadosQualidadeRepository>();
        services.AddScoped<ISessaoUtilizadorRepository, SessaoUtilizadorRepository>();
        services.AddScoped<IRepositorioVolume, RepositorioVolume>();
        services.AddScoped<IConsultasVolume, ConsultasVolume>();
        services.AddScoped<IConsultasCobertura, ConsultasCobertura>();
        services.AddScoped<IConsultasPaineis, ConsultasPaineis>();
        services.AddScoped<IConsultasAreaFront, ConsultasAreaFront>();
        services.AddScoped<IPagamentoIndemnizacaoRepository, PagamentoIndemnizacaoRepository>();
        services.AddScoped<IAnexoRepository, AnexoRepository>();
        services.AddScoped<IRelatorioMissaoRepository, RelatorioMissaoRepository>();
        services.AddScoped<IChaveIdempotenciaRepository, ChaveIdempotenciaRepository>();
        services.AddScoped<IArmazenamentoFicheiros, Volume.ArmazenamentoFicheiros>();
        services.AddScoped<IImportadorObservacoesMassa, Volume.ImportadorObservacoesMassa>();
        services.AddScoped<DadosReferenciaSeeder>();
        services.AddScoped<InametSeeder>();
        services.AddScoped<IDadosReferenciaSeeder>(sp => sp.GetRequiredService<DadosReferenciaSeeder>());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, LuandaClock>();
        return services;
    }
}