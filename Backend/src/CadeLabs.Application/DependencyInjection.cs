using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<OpcoesCobertura>(); // a API substitui pelos valores da secção "Cobertura"
        services.AddScoped<IFonteChuvaService, FonteChuvaService>();
        services.AddScoped<IAgricultorService, AgricultorService>();
        services.AddScoped<IContaService, ContaService>();
        services.AddScoped<IAcessoDadosService, AcessoDadosService>();
        services.AddScoped<IFazendaService, FazendaService>();
        services.AddScoped<IParcelaService, ParcelaService>();
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<IEstacaoService, EstacaoService>();
        services.AddScoped<ICotacaoService, CotacaoService>();
        services.AddScoped<Subscricao.IDataSubscricao, Subscricao.DataSubscricao>();
        services.AddScoped<Subscricao.IReferenciaService, Subscricao.ReferenciaService>();
        services.AddScoped<Subscricao.ICalculoRisco, Subscricao.CalculoRisco>();
        services.AddScoped<Subscricao.ICulturasProvinciaService, Subscricao.CulturasDaProvincia>();
        services.AddScoped<Subscricao.ISinalGgpnService, Subscricao.SinalGgpnService>();
        services.AddScoped<IRiscoService, RiscoService>();
        services.AddScoped<IApoliceService, ApoliceService>();
        services.AddScoped<IPropostaService, PropostaService>();
        services.AddScoped<IVistoriaPropostaService, VistoriaPropostaService>();
        services.AddScoped<IAvisosInspectorService, AvisosInspectorService>();
        services.AddScoped<IEventoSinistroService, EventoSinistroService>();
        services.AddScoped<ISerieIndiceService, SerieIndiceService>();
        services.AddScoped<IIndiceApoliceService, IndiceApoliceService>();
        services.AddScoped<IQuarentenaChuvaService, QuarentenaChuvaService>();
        services.AddScoped<IEstacaoNossaService, EstacaoNossaService>();
        services.AddScoped<ICoberturaService, CoberturaService>();
        services.AddScoped<IMissaoService, MissaoService>();
        services.AddScoped<IAccoesDisponiveis, AccoesDisponiveis>();
        services.AddScoped<IEcrasService, EcrasService>();
        // Fecho dos dados.
        services.AddSingleton<OpcoesQualidade>();        // a API substitui pelos valores da secção "Qualidade"
        services.AddSingleton<OpcoesFontesExternas>();   // a API substitui pelos valores da secção "FontesExternas"
        services.AddScoped<IQualidadeDadosService, QualidadeDadosService>();
        services.AddScoped<IActualizacaoFontesExternasService, ActualizacaoFontesExternasService>();
        services.AddScoped<IGeoespacialService, GeoespacialService>();
        services.AddScoped<IDadosEstadoService, DadosEstadoService>();
        services.AddScoped<IBacktestCalibracaoService, BacktestCalibracaoService>();
        services.AddScoped<IEventosAutomaticosService, EventosAutomaticosService>();
        services.AddScoped<IImportacaoFicheiroService, ImportacaoFicheiroService>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, BacktestExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, CalibracaoExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Volume.AvaliarQualidadeExecutor>();
        services.AddScoped<Demo.IDemoFluxoService, Demo.DemoFluxoService>();
        services.AddScoped<Demo.IDemoSessaoService, Demo.DemoSessaoService>();
        services.AddScoped<INotificacaoService, NotificacaoService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IAuditoriaSegurancaService, AuditoriaSegurancaService>();
        services.AddScoped<ICasoRegisto, CasoRegisto>();
        services.AddScoped<IIndemnizacaoService, IndemnizacaoService>();
        services.AddScoped<ICasoService, CasoService>();
        services.AddScoped<IEventoProcessor, EventoProcessor>();
        services.AddScoped<IExplicacaoService, ExplicacaoService>();
        services.AddScoped<IPainelService, PainelService>();
        services.AddScoped<IAgenteSistema, AgenteSistema>();
        services.AddScoped<IPagamentoIndemnizacaoRegisto, PagamentoIndemnizacaoRegisto>();
        services.AddScoped<IPagamentoIndemnizacaoService, PagamentoIndemnizacaoService>();
        services.AddScoped<ICarteiraService, CarteiraService>();
        services.AddScoped<IFilaTrabalhoService, FilaTrabalhoService>();
        services.AddScoped<IIdempotenciaService, IdempotenciaService>();
        services.AddScoped<ICasoFluxoService, CasoFluxoService>();
        services.AddScoped<IClimaApoliceService, ClimaApoliceService>();
        services.AddScoped<IEcrasCampoService, EcrasCampoService>();
        services.AddScoped<IAreaAgricultorService, AreaAgricultorService>();
        services.AddScoped<IListasDadosService, ListasDadosService>();
        services.AddScoped<IMissaoCampoService, MissaoCampoService>();
        services.AddScoped<IAnexoService, AnexoService>();
        services.AddScoped<IDemoService, DemoService>();
        services.AddSingleton<OpcoesObservacoes>();   // a API substitui pelos valores da secção "Observacoes"
        services.AddSingleton<OpcoesFonteSimulada>(); // idem, secção "FonteSimulada"
        services.AddScoped<IObservacaoService, ObservacaoService>();
        services.AddScoped<IFonteDadosService, FonteDadosService>();
        services.AddScoped<IConsensoService, ConsensoService>();
        services.AddSingleton<OpcoesOnboarding>();    // a API substitui pelos valores da secção "Onboarding"
        services.AddScoped<IOnboardingFonteService, OnboardingFonteService>();
        services.AddSingleton<OpcoesPacotes>();       // a API substitui pelos valores da secção "Pacotes"
        services.AddScoped<IPacoteImportacaoService, PacoteImportacaoService>();
        services.AddScoped<IParametroActuarialService, ParametroActuarialService>();
        services.AddScoped<ICamadaGeograficaService, CamadaGeograficaService>();
        // P1e: trabalhos em segundo plano, importação em massa, pré-cálculos e consultas.
        services.AddSingleton<OpcoesTrabalhos>();     // a API substitui pelos valores das secções "Trabalhos", "Uploads", "Climatologia" e "Consultas"
        services.AddSingleton<OpcoesUploads>();
        services.AddSingleton<OpcoesClimatologia>();
        services.AddSingleton<OpcoesConsultas>();
        services.AddSingleton<IVersoesRecursos, VersoesRecursos>();
        services.AddScoped<Trabalhos.TrabalhoService>();
        services.AddScoped<Trabalhos.ITrabalhoService>(sp => sp.GetRequiredService<Trabalhos.TrabalhoService>());
        services.AddScoped<Volume.IImportacaoMassaService, Volume.ImportacaoMassaService>();
        services.AddScoped<Volume.IConsultasVolumeService, Volume.ConsultasVolumeService>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Volume.ImportarObservacoesExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Volume.RecalcularPentadasExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Volume.RecalcularClimatologiaExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Onboarding.Pacotes.ValidarPacoteExecutor>();
        services.AddScoped<Trabalhos.IExecutorTrabalho, Onboarding.Pacotes.AceitarPacoteExecutor>();
        // Contratos de observação (várias versões em paralelo) e adaptadores, resolvidos pela chave FonteDados.TipoAdapter.
        services.AddSingleton<IContratoObservacao, ContratoObservacaoV1>();
        services.AddSingleton<IRegistoContratos, RegistoContratos>();
        services.AddScoped<IFonteClimaticaAdapter, ImportadorFicheiroAdapter>();
        services.AddScoped<IFonteClimaticaAdapter, FonteSimuladaAdapter>();
        return services;
    }
}