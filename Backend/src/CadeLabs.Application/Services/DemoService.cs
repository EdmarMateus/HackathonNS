using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Models;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Cenários de demonstração na Huíla (estação INAMET Lubango).
/// A e B criam a apólice já activa (sementeira há 60 dias, sem passar pela elegibilidade) com a Fase 1 fechada;
/// a Fase 2 chega dia a dia com /avancar. B2 passa pela elegibilidade e é recusado.
/// A e B partilham a estação e as datas, por isso criar um deles apaga o outro.
/// </summary>
public class DemoService(
    IDadosReferenciaSeeder seeder,
    IDemoRepository demoRepository,
    IAgricultorService agricultorService,
    IFazendaService fazendaService,
    IParcelaService parcelaService,
    IApoliceService apoliceService,
    IApoliceRepository apoliceRepository,
    IAgricultorRepository agricultorRepository,
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IMotorParametricoService motor,
    IIngestaoService ingestaoService,
    IAcompanhamentoService acompanhamentoService,
    INotificacaoService notificacaoService,
    IClock clock,
    IUnitOfWork unitOfWork) : IDemoService
{
    public const int DiasDesdeSementeira = 60;
    public const int DiasAteAdesao = 3;
    public const int DiasSementeiraForaDoPrazo = 30;
    public const int DiasSementeiraCulturaSemProduto = 5;

    private record Perfil(string Nome, string Email, string Nif, string Telefone, string Fazenda, string Parcela, Cultura Cultura, decimal AreaParcela);

    private static readonly Perfil PerfilA = new("[DEMO] Mateus Kandimba · Cenário A", "demo.cenario-a@cadelabs.ao", "DEMO000A", "923000001",
        "Lavra Demo A", "Parcela de milho", Cultura.Milho, 2m);
    private static readonly Perfil PerfilB = new("[DEMO] Teresa Ndala · Cenário B", "demo.cenario-b@cadelabs.ao", "DEMO000B", "923000002",
        "Lavra Demo B", "Parcela de milho", Cultura.Milho, 2m);
    private static readonly Perfil PerfilB2Cultura = new("[DEMO] Paulo Chissola · Cenário B2 (cultura sem seguro)", "demo.cenario-b2-cultura@cadelabs.ao", "DEMO0B2C", "923000003",
        "Lavra Demo B2 cultura", "Parcela de mandioca", Cultura.Mandioca, 1m);
    private static readonly Perfil PerfilB2Prazo = new("[DEMO] Rosa Tchipa · Cenário B2 (fora do prazo)", "demo.cenario-b2-prazo@cadelabs.ao", "DEMO0B2P", "923000004",
        "Lavra Demo B2 prazo", "Parcela de milho", Cultura.Milho, 2m);

    public async Task<DemoCenarioResponse> CriarCenarioAsync(CenarioDemo cenario, VarianteRecusa? variante, CancellationToken ct)
    {
        await seeder.SeedAsync(ct);
        return cenario switch
        {
            CenarioDemo.A or CenarioDemo.B => await CriarActivaAsync(cenario, ct),
            CenarioDemo.B2 => await CriarRecusadaAsync(variante ?? VarianteRecusa.CulturaSemProduto, ct),
            _ => throw new DomainException("Cenário desconhecido. Use A, B ou B2.")
        };
    }

    public async Task<DemoAvancarResponse> AvancarAsync(Guid apoliceId, int? dias, int? ateDia, CancellationToken ct)
    {
        await seeder.SeedAsync(ct);

        var apolice = await apoliceRepository.GetByIdAsync(apoliceId, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        var cenario = await IdentificarCenarioAsync(apolice, ct);
        if (apolice.Estado is not (EstadoApolice.Activa or EstadoApolice.Encerrada))
            throw new DomainException("Só uma apólice activa (ou já encerrada) pode avançar.");

        var produto = await produtoRepository.GetByIdAsync(apolice.ProdutoId!.Value, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var fase2 = produto.Fases.OrderBy(f => f.DiaInicio).Last();
        var roteiro = cenario == CenarioDemo.A ? RoteirosChuva.Fase2CenarioA : RoteirosChuva.Fase2CenarioB;
        var diasFase = fase2.DiaFim - fase2.DiaInicio + 1;
        if (roteiro.Count != diasFase)
            throw new DomainException($"O roteiro de chuva tem {roteiro.Count} dias, mas a fase tem {diasFase}.");

        var inicio = apolice.DataSementeira.AddDays(fase2.DiaInicio);
        var existentes = await observacaoRepository.ListAsync(apolice.EstacaoId!.Value, inicio, inicio.AddDays(diasFase - 1), ct);
        var ultimoDia = existentes.Count == 0 ? 0 : existentes.Max(o => o.Data.DayNumber - inicio.DayNumber + 1);

        int de, ate;
        if (ateDia is not null)
        {
            if (ateDia < 1 || ateDia > diasFase)
                throw new DomainException($"ateDia tem de estar entre 1 e {diasFase}.");
            (de, ate) = (1, ateDia.Value);
        }
        else
        {
            var n = dias ?? 1;
            if (n < 1 || n > diasFase)
                throw new DomainException($"dias tem de estar entre 1 e {diasFase}.");
            ate = Math.Min(diasFase, ultimoDia + n);
            de = Math.Min(ultimoDia + 1, ate); // fase completa: reenvia o último dia (sem efeitos)
        }

        var enviadas = new List<LeituraEnviadaResponse>();
        for (var dia = de; dia <= ate; dia++)
        {
            var data = inicio.AddDays(dia - 1);
            var r = await ingestaoService.ReceberChuvaAsync(
                new ChuvaRecebidaRequest(apolice.EstacaoId!.Value, data, roteiro[dia - 1], FonteDados.Simulada), ct);
            enviadas.Add(new LeituraEnviadaResponse(dia, data, roteiro[dia - 1], r.EventoNovo));
        }

        return new DemoAvancarResponse(cenario.ToString(), Math.Max(ate, ultimoDia), diasFase, enviadas,
            await acompanhamentoService.GetAsync(apolice.Id, ct));
    }

    public async Task<DemoRemocaoResponse> RemoverAsync(CancellationToken ct)
    {
        await seeder.SeedAsync(ct);
        return new DemoRemocaoResponse(await demoRepository.RemoverAgricultoresDemoAsync(null, ct));
    }

    private async Task<DemoCenarioResponse> CriarActivaAsync(CenarioDemo cenario, CancellationToken ct)
    {
        var perfil = cenario == CenarioDemo.A ? PerfilA : PerfilB;
        await demoRepository.RemoverAgricultoresDemoAsync([PerfilA.Email, PerfilB.Email], ct);

        var produto = await produtoRepository.GetActiveByCulturaAsync(Cultura.Milho, ct)
            ?? throw new DomainException("Produto de milho em falta.");
        var estacao = await estacaoRepository.GetByNomeAsync(DadosReferencia.NomeEstacaoLubango, ct)
            ?? throw new DomainException($"Estação {DadosReferencia.NomeEstacaoLubango} em falta.");
        var fases = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        if (fases.Count != 2 || RoteirosChuva.Fase1.Count != fases[0].DiaFim - fases[0].DiaInicio + 1)
            throw new DomainException("O produto de milho não tem as duas fases de 30 dias esperadas pela demonstração.");

        var (agricultorId, fazendaId, parcela) = await CriarDonoAsync(perfil, ct);

        var sementeira = clock.Hoje.AddDays(-DiasDesdeSementeira);
        var adesao = clock.ParaUtc(sementeira.AddDays(DiasAteAdesao), new TimeOnly(9, 0));
        var capital = parcela.AreaHectares * produto.CapitalPorHectare;
        var premio = PremioCalculator.Calcular(capital, produto);

        var apolice = new Apolice
        {
            Numero = NumeroApolice.Gerar(clock),
            ParcelaId = parcela.Id,
            ProdutoId = produto.Id,
            EstacaoId = estacao.Id,
            Capital = capital,
            DataSementeira = sementeira,
            Estado = EstadoApolice.Activa,
            PremioPuro = premio.Puro,
            Margem = premio.Margem,
            Imposto = premio.Imposto,
            PremioTotal = premio.Total,
            DataAdesao = adesao,
            DataActivacao = adesao
        };
        await apoliceRepository.AddAsync(apolice, ct);
        await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceActiva, MensagensNotificacao.TituloApoliceActiva,
            MensagensNotificacao.ApoliceActiva(apolice, produto, estacao), adesao, ct);
        await unitOfWork.SaveChangesAsync(ct);

        // Chuva: limpa leituras simuladas antigas da janela e carrega a Fase 1 completa (74 mm).
        await observacaoRepository.DeleteSimuladasAsync(estacao.Id, sementeira, sementeira.AddDays(fases[^1].DiaFim), ct);
        for (var i = 0; i < RoteirosChuva.Fase1.Count; i++)
        {
            var data = sementeira.AddDays(fases[0].DiaInicio + i);
            var leitura = await observacaoRepository.GetAsync(estacao.Id, data, ct);
            if (leitura is null)
            {
                leitura = new ObservacaoChuva { EstacaoId = estacao.Id, Data = data };
                await observacaoRepository.AddAsync(leitura, ct);
            }
            leitura.Milimetros = RoteirosChuva.Fase1[i];
            leitura.Fonte = FonteDados.Simulada;
            leitura.RecebidoEm = clock.ParaUtc(data, new TimeOnly(18, 0));
        }
        await unitOfWork.SaveChangesAsync(ct);

        await motor.AvaliarApoliceAsync(apolice, ct); // fecha a Fase 1 (74 mm ≥ 60 mm → 0 AOA)

        var descricao = cenario == CenarioDemo.A
            ? "Apólice activa de milho (2 ha, capital 500 000 AOA) na Huíla. Fase 1 fechada com 74 mm (sem perda). " +
              "Na floração vão chegar 44 mm no total, abaixo do gatilho de 90 mm → indemnização de 230 000 AOA."
            : "Apólice activa de milho (2 ha, capital 500 000 AOA) na Huíla. Fase 1 fechada com 74 mm (sem perda). " +
              "Na floração vão chegar 118 mm no total, acima do gatilho de 90 mm → sem indemnização.";

        return new DemoCenarioResponse(cenario.ToString(), descricao,
            $"POST /api/v1/demo/apolices/{apolice.Id}/avancar (?dias=N ou ?ateDia=30) envia a chuva da floração dia a dia.",
            agricultorId, fazendaId, parcela.Id, ApoliceMapper.ToResponse(apolice, clock),
            await acompanhamentoService.GetAsync(apolice.Id, ct));
    }

    private async Task<DemoCenarioResponse> CriarRecusadaAsync(VarianteRecusa variante, CancellationToken ct)
    {
        var perfil = variante == VarianteRecusa.ForaDoPrazo ? PerfilB2Prazo : PerfilB2Cultura;
        await demoRepository.RemoverAgricultoresDemoAsync([perfil.Email], ct);

        var (agricultorId, fazendaId, parcela) = await CriarDonoAsync(perfil, ct);
        var sementeira = clock.Hoje.AddDays(variante == VarianteRecusa.ForaDoPrazo ? -DiasSementeiraForaDoPrazo : -DiasSementeiraCulturaSemProduto);

        // Passa pela elegibilidade normal (ApoliceService → CotacaoService → ElegibilidadeService)
        var apolice = await apoliceService.CreateAsync(new CreateApoliceRequest(parcela.Id, sementeira, null), ct);

        var descricao = variante == VarianteRecusa.ForaDoPrazo
            ? $"Milho semeado há {DiasSementeiraForaDoPrazo} dias: o prazo de adesão (15 dias após a sementeira) já passou."
            : "Mandioca: ainda não existe produto de seguro para esta cultura.";

        return new DemoCenarioResponse($"B2-{variante}", descricao,
            "Mostrar o campo motivoRecusa e a notificação \"Pedido de seguro recusado\".",
            agricultorId, fazendaId, parcela.Id, apolice, await acompanhamentoService.GetAsync(apolice.Id, ct));
    }

    /// <summary>Cria agricultor, fazenda e parcela pelos serviços normais (com as mesmas validações).</summary>
    private async Task<(Guid AgricultorId, Guid FazendaId, ParcelaResponse Parcela)> CriarDonoAsync(Perfil p, CancellationToken ct)
    {
        var agricultor = await agricultorService.CreateAsync(new CreateAgricultorRequest(p.Nome, p.Email, p.Nif, p.Telefone), ct);
        var fazenda = await fazendaService.CreateAsync(new CreateFazendaRequest(agricultor.Id, p.Fazenda, 5m,
            new LocalizacaoRequest(Provincia.Huila, "Lubango", null, "Lavra de demonstração", -14.95, 13.55, 15, OrigemCoordenadas.Gps)), ct);
        var parcela = await parcelaService.CreateAsync(new CreateParcelaRequest(fazenda.Id, p.Parcela, p.Cultura, p.AreaParcela), ct);
        return (agricultor.Id, fazenda.Id, parcela);
    }

    private async Task<CenarioDemo> IdentificarCenarioAsync(Apolice apolice, CancellationToken ct)
    {
        var parcela = await parcelaRepository.GetByIdAsync(apolice.ParcelaId, ct);
        var fazenda = parcela is null ? null : await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct);
        var agricultor = fazenda is null ? null : await agricultorRepository.GetByIdAsync(fazenda.AgricultorId, ct);

        return agricultor?.Email switch
        {
            var e when e == PerfilA.Email => CenarioDemo.A,
            var e when e == PerfilB.Email => CenarioDemo.B,
            _ => throw new DomainException("Só as apólices dos cenários A e B da demonstração avançam dia a dia.")
        };
    }
}
