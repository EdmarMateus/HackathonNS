using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Carteira de demonstração e limpeza. As apólices passam pelo fluxo real (simulação, proposta, pagamento, emissão).</summary>
public class DemoService(IDadosReferenciaSeeder seeder, IDemoRepository demoRepository, IDemoFluxoService fluxo, IAuditoriaService auditoria,
    IUnitOfWork unitOfWork, IAgenteSistema? agente = null) : IDemoService
{
    /// <param name="IndicePct">Chuva do período, em % da normal, se a campanha já terminou; nulo: apólice da próxima campanha.</param>
    private record Item(string Codigo, string Nome, LocalDemo Local, decimal Area, decimal? IndicePct, string Nota);

    // Icolo e Bengo fica de fora: sem solo apto segundo o GGPN, nenhuma cultura se segura lá.
    private static readonly Item[] Carteira =
    [
        new("01", "Ana Mbala", LocalDemo.Huila, 3m, 55m, "Campanha anterior: seca moderada."),
        new("02", "Domingos Kassoma", LocalDemo.Huila, 2m, 100m, "Campanha anterior: chuva normal, sem indemnização."),
        new("03", "Luísa Tchikanha", LocalDemo.Huila, 1m, null, "Próxima campanha: cobertura por começar."),
        new("04", "Marta Chilombo", LocalDemo.CuanzaSul, 2m, 40m, "Campanha anterior: seca severa."),
        new("05", "Pedro Muachissengue", LocalDemo.CuanzaSul, 1.5m, 110m, "Campanha anterior: chuva normal, sem indemnização."),
        new("06", "Rosa Kalunga", LocalDemo.CuanzaSul, 1.5m, null, "Próxima campanha: cobertura por começar."),
        new("07", "Cooperativa Ngola", LocalDemo.Huila, 10m, 165m, "Campanha anterior: excesso moderado em 10 ha."),
        new("08", "António Kiala", LocalDemo.Huila, 2m, null, "Próxima campanha: cobertura por começar.")
    ];

    public async Task<DemoCarteiraResponse> CriarCarteiraAsync(CancellationToken ct)
    {
        using var _ = agente?.Activar();
        await seeder.SeedAsync(ct);
        await demoRepository.RemoverAgricultoresDemoAsync(Carteira.Select(Email).ToList(), ct);
        var itens = new List<DemoCarteiraItemResponse>();
        foreach (var i in Carteira)
        {
            var pessoa = new PessoaDemo($"[DEMO] Carteira · {i.Nome}", Email(i), $"DEMOCT{i.Codigo}", $"92310{i.Codigo}00");
            var (_, _, apolice) = await fluxo.EmitirAsync(pessoa, i.Local, i.Area, i.IndicePct is not null, ct);
            var evento = i.IndicePct is { } pct ? await fluxo.GerarEventoAsync(apolice, pct, ct) : null;
            itens.Add(new(i.Codigo, pessoa.Nome, i.Local.Provincia.GetDescription(), apolice.Id, apolice.Numero, apolice.Estado, apolice.Capital,
                evento?.ValorCalculado, evento?.Estado, i.Nota));
        }
        await auditoria.RegistarAsync(AccoesAuditoria.CenarioDemo, EntidadesAuditoria.Demo, null, $"Carteira de demonstração criada: {itens.Count} apólices.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new(itens.Count, "Carteira [DEMO] recriada.", itens);
    }

    public async Task<DemoRemocaoResponse> RemoverAsync(CancellationToken ct)
    {
        await seeder.SeedAsync(ct);
        var removidos = await demoRepository.RemoverAgricultoresDemoAsync(null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.RemoverDemo, EntidadesAuditoria.Demo, null,
            $"Removidos {removidos} agricultores [DEMO] e os dados que dependiam deles.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new DemoRemocaoResponse(removidos);
    }

    private static string Email(Item i) => $"demo.carteira-{i.Codigo}@cadelabs.ao";
}
