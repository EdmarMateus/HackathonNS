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
        services.AddScoped<IFazendaService, FazendaService>();
        services.AddScoped<IParcelaService, ParcelaService>();
        services.AddScoped<IElegibilidadeService, ElegibilidadeService>();
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<IEstacaoService, EstacaoService>();
        services.AddScoped<ICotacaoService, CotacaoService>();
        services.AddScoped<IApoliceService, ApoliceService>();
        services.AddScoped<INotificacaoService, NotificacaoService>();
        services.AddScoped<IMotorParametricoService, MotorParametricoService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<ICasoRegisto, CasoRegisto>();
        services.AddScoped<IIndemnizacaoService, IndemnizacaoService>();
        services.AddScoped<ICasoService, CasoService>();
        services.AddScoped<IEventoProcessor, EventoProcessor>();
        services.AddScoped<IExplicacaoService, ExplicacaoService>();
        services.AddScoped<IPainelService, PainelService>();
        services.AddScoped<IDemoService, DemoService>();
        services.AddSingleton<OpcoesObservacoes>();   // a API substitui pelos valores da secção "Observacoes"
        services.AddSingleton<OpcoesFonteSimulada>(); // idem, secção "FonteSimulada"
        services.AddScoped<IObservacaoService, ObservacaoService>();
        services.AddScoped<IFonteDadosService, FonteDadosService>();
        services.AddScoped<IConsensoService, ConsensoService>();
        services.AddSingleton<OpcoesOnboarding>();    // a API substitui pelos valores da secção "Onboarding"
        services.AddScoped<IOnboardingFonteService, OnboardingFonteService>();
        services.AddScoped<IParametroActuarialService, ParametroActuarialService>();
        services.AddScoped<ICamadaGeograficaService, CamadaGeograficaService>();
        // Contratos de observação (várias versões em paralelo) e adaptadores, resolvidos pela chave FonteDados.TipoAdapter.
        services.AddSingleton<IContratoObservacao, ContratoObservacaoV1>();
        services.AddSingleton<IRegistoContratos, RegistoContratos>();
        services.AddScoped<IFonteClimaticaAdapter, ImportadorFicheiroAdapter>();
        services.AddScoped<IFonteClimaticaAdapter, FonteSimuladaAdapter>();
        return services;
    }
}