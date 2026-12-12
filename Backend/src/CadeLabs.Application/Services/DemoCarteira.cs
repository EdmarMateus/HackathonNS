using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Models;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Services;

/// <summary>
/// Cenário C (dados insuficientes) e carteira de demonstração.
/// Para não misturar chuvas, cada apólice usa uma janela de datas que não se sobrepõe às outras na mesma estação:
///   Lubango: A/B hoje−60..−1 · C hoje−120..−61 · carteira hoje−300..−241
///   Huambo, Benguela, Sumbe, Malanje: janelas da carteira separadas (ver <see cref="Carteira"/>).
/// As leituras são gravadas como Simulada; leituras reais (Inamet) já existentes nunca são substituídas.
/// </summary>
public partial class DemoService
{
    public const int DiasSementeiraCenarioC = 120;

    private static readonly Perfil PerfilC = new("[DEMO] Joana Kalandula · Cenário C", "demo.cenario-c@cadelabs.ao", "DEMO000C", "923000005",
        "Lavra Demo C", "Parcela de milho", Cultura.Milho, 2m);

    private record Local(Provincia Provincia, string Municipio, string Estacao, double Lat, double Lon);

    private static readonly Local Lubango = new(Provincia.Huila, "Lubango", DadosReferencia.NomeEstacaoLubango, -14.93, 13.51);
    private static readonly Local Huambo = new(Provincia.Huambo, "Huambo", "INAMET Huambo", -12.79, 15.75);
    private static readonly Local Benguela = new(Provincia.Benguela, "Benguela", "INAMET Benguela", -12.59, 13.42);
    private static readonly Local Sumbe = new(Provincia.CuanzaSul, "Sumbe", "INAMET Sumbe", -11.22, 13.86);
    private static readonly Local Malanje = new(Provincia.Malanje, "Malanje", "INAMET Malanje", -9.55, 16.36);

    private enum ModoCarteira { Activa, Elegibilidade }

    /// <param name="Fase1">(mm totais, dias com leitura a partir do início da fase).</param>
    private record ItemCarteira(string Codigo, string Nome, Local Local, Cultura Cultura, decimal Area, int DiasDesdeSementeira,
        ModoCarteira Modo, (int Mm, int Dias)? Fase1, (int Mm, int Dias)? Fase2, bool PagarIndemnizacao, string Nota)
    {
        public string Email => $"demo.carteira-{Codigo}@cadelabs.ao";
        public string Nif => $"DEMOCT{Codigo}";
    }

    private static readonly ItemCarteira[] Carteira =
    [
        new("01", "[DEMO] Carteira · Ana Mbala", Lubango, Cultura.Milho, 3m, 300, ModoCarteira.Activa, (40, 30), (50, 30), false,
            "Campanha anterior com seca nas duas fases → 450 000 AOA, autorizada automaticamente (abaixo do limite)."),
        new("02", "[DEMO] Carteira · Domingos Kassoma", Lubango, Cultura.Mandioca, 1m, 5, ModoCarteira.Elegibilidade, null, null, false,
            "Mandioca: sem produto de seguro → pedido recusado."),
        new("03", "[DEMO] Carteira · Luísa Tchikanha", Lubango, Cultura.Milho, 1m, 5, ModoCarteira.Elegibilidade, null, null, false,
            "Pedido aceite, a aguardar o pagamento do prémio."),
        new("04", "[DEMO] Carteira · Eduardo Sapalo", Huambo, Cultura.Milho, 2m, 25, ModoCarteira.Activa, (45, 25), null, false,
            "Campanha em curso: estabelecimento ainda em observação."),
        new("05", "[DEMO] Carteira · Marta Chilombo", Huambo, Cultura.Milho, 2m, 200, ModoCarteira.Activa, (80, 30), (120, 30), false,
            "Chuva normal → sem indemnização."),
        new("06", "[DEMO] Carteira · Fazenda Cooperativa Ngola", Huambo, Cultura.Milho, 10m, 130, ModoCarteira.Activa, (15, 30), (40, 30), false,
            "Seca grave em 10 ha → 2 250 000 AOA, acima do limite → aguarda autorização + processo."),
        new("07", "[DEMO] Carteira · Isabel Cachimbombo", Benguela, Cultura.Milho, 2m, 40, ModoCarteira.Activa, (70, 30), (30, 10), false,
            "Estabelecimento fechado sem perda; floração em curso."),
        new("08", "[DEMO] Carteira · Joaquim Ndumbu", Benguela, Cultura.Milho, 2m, 150, ModoCarteira.Activa, (65, 30), (60, 30), true,
            "Floração com 60 mm → 150 000 AOA, autorizada e paga (simulação)."),
        new("09", "[DEMO] Carteira · Rosa Kalunga", Sumbe, Cultura.Milho, 1.5m, 10, ModoCarteira.Activa, (20, 10), null, false,
            "Semeado há 10 dias: em observação."),
        new("10", "[DEMO] Carteira · Pedro Muachissengue", Sumbe, Cultura.Milho, 1.5m, 160, ModoCarteira.Activa, (70, 30), (100, 30), false,
            "Chuva normal → sem indemnização."),
        new("11", "[DEMO] Carteira · Teresa Mussungo", Malanje, Cultura.Milho, 2m, 50, ModoCarteira.Activa, (66, 30), (50, 20), false,
            "Floração em curso: 50 mm em 20 dias."),
        new("12", "[DEMO] Carteira · António Kiala", Malanje, Cultura.Milho, 2m, 180, ModoCarteira.Activa, (62, 30), (95, 30), false,
            "Chuva normal → sem indemnização.")
    ];

    // ---------- Cenário C ----------

    private async Task<DemoCenarioResponse> CriarCenarioCAsync(CancellationToken ct)
    {
        await demoRepository.RemoverAgricultoresDemoAsync([PerfilC.Email], ct);
        var produto = await ProdutoMilhoAsync(ct);
        var fases = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        if (fases.Count != 2 || fases[0].DiaFim - fases[0].DiaInicio + 1 != 30 || fases[1].DiaFim - fases[1].DiaInicio + 1 != 30)
            throw new DomainException("O produto de milho activo não tem as duas fases de 30 dias esperadas pelo cenário C.");

        var sementeira = clock.Hoje.AddDays(-DiasSementeiraCenarioC);
        var (agricultorId, fazendaId, parcela) = await CriarDonoEmAsync(PerfilC, Lubango, 5m, ct);
        var (apolice, estacao) = await CriarApoliceActivaAsync(parcela, produto, Lubango, sementeira, ct);

        // Fase 1 completa (74 mm); floração só com 20 de 30 dias (falta do dia 20 ao 29; o último dia chegou).
        var chuva = new Dictionary<DateOnly, decimal>();
        for (var i = 0; i < 30; i++)
            chuva[sementeira.AddDays(fases[0].DiaInicio + i)] = RoteirosChuva.Fase1[i];
        var diasFase2 = Enumerable.Range(0, 19).Append(29).ToList();
        foreach (var i in diasFase2)
            chuva[sementeira.AddDays(fases[1].DiaInicio + i)] = RoteirosChuva.Fase2CenarioB[i];
        await CarregarChuvaAsync(estacao.Id, sementeira, sementeira.AddDays(fases[^1].DiaFim), chuva, ct);

        await motor.AvaliarApoliceAsync(apolice, ct); // Fase 1 fecha (0 AOA); Fase 2 fica suspensa → caso DadosInsuficientes

        var faltaDe = sementeira.AddDays(fases[1].DiaInicio + 19);
        var faltaAte = sementeira.AddDays(fases[1].DiaInicio + 28);
        return new DemoCenarioResponse("C",
            "Apólice activa de milho (2 ha) na Huíla. Fase 1 fechada com 74 mm. Na floração a estação INAMET Lubango só enviou 20 de 30 dias " +
            "(mínimo 80%): a decisão fica suspensa — não é zero — e abre-se um processo de dados insuficientes.",
            $"GET /api/v1/casos?tipo=DadosInsuficientes para ver o processo. Para resolver, envie as leituras em falta " +
            $"({faltaDe:yyyy-MM-dd} a {faltaAte:yyyy-MM-dd}) por POST /api/v1/eventos/inamet/chuva para a estação {estacao.Id}: a fase fecha sozinha.",
            agricultorId, fazendaId, parcela.Id, ApoliceMapper.ToResponse(apolice, clock),
            await explicacaoService.GetAsync(apolice.Id, ct));
    }

    // ---------- Carteira ----------

    public async Task<DemoCarteiraResponse> CriarCarteiraAsync(CancellationToken ct)
    {
        await seeder.SeedAsync(ct);
        await demoRepository.RemoverAgricultoresDemoAsync(Carteira.Select(c => c.Email).ToList(), ct);
        var produto = await ProdutoMilhoAsync(ct);
        var fases = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        var itens = new List<DemoCarteiraItemResponse>();

        foreach (var item in Carteira)
        {
            var sementeira = clock.Hoje.AddDays(-item.DiasDesdeSementeira);
            var (_, _, parcela) = await CriarDonoEmAsync(
                new Perfil(item.Nome, item.Email, item.Nif, $"92310{item.Codigo}00", $"Lavra {item.Codigo}", $"Parcela {item.Codigo}", item.Cultura, item.Area),
                item.Local, Math.Max(5m, item.Area), ct);

            Apolice apolice;
            if (item.Modo == ModoCarteira.Elegibilidade)
            {
                var criada = await apoliceService.CreateAsync(new CreateApoliceRequest(parcela.Id, sementeira, null), ct);
                apolice = (await apoliceRepository.GetByIdAsync(criada.Id, ct))!;
            }
            else
            {
                (apolice, var estacao) = await CriarApoliceActivaAsync(parcela, produto, item.Local, sementeira, ct);
                var chuva = new Dictionary<DateOnly, decimal>();
                if (item.Fase1 is { } f1)
                    Adicionar(chuva, sementeira.AddDays(fases[0].DiaInicio), SerieComTotal(f1.Mm, f1.Dias));
                if (item.Fase2 is { } f2 && fases.Count > 1)
                    Adicionar(chuva, sementeira.AddDays(fases[1].DiaInicio), SerieComTotal(f2.Mm, f2.Dias));
                await CarregarChuvaAsync(estacao.Id, sementeira, sementeira.AddDays(fases[^1].DiaFim), chuva, ct);
                await motor.AvaliarApoliceAsync(apolice, ct);

                if (item.PagarIndemnizacao)
                    await PagarDemoAsync(apolice, ct);
            }

            var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
            itens.Add(new DemoCarteiraItemResponse(item.Codigo, item.Nome, item.Local.Provincia.GetDescription(), apolice.Id, apolice.Numero,
                apolice.Estado, apolice.Capital, indemnizacao?.ValorCalculado, indemnizacao?.Estado, item.Nota));
        }

        await auditoria.RegistarAsync(AccoesAuditoria.CenarioDemo, EntidadesAuditoria.Demo, null,
            $"Carteira de demonstração criada: {itens.Count} apólices em {itens.Select(i => i.Provincia).Distinct().Count()} províncias.", ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new DemoCarteiraResponse(itens.Count,
            "Carteira [DEMO] recriada. Veja GET /api/v1/painel/indicadores, GET /api/v1/indemnizacoes e GET /api/v1/casos.", itens);
    }

    // ---------- Auxiliares ----------

    private async Task<ProdutoSeguro> ProdutoMilhoAsync(CancellationToken ct) =>
        await produtoRepository.GetActiveByCulturaAsync(Cultura.Milho, ct)
        ?? throw new DomainException("Produto de milho em falta.");

    private async Task<(Guid AgricultorId, Guid FazendaId, ParcelaResponse Parcela)> CriarDonoEmAsync(Perfil p, Local local, decimal areaFazenda, CancellationToken ct)
    {
        var agricultor = await agricultorService.CreateAsync(new CreateAgricultorRequest(p.Nome, p.Email, p.Nif, p.Telefone), ct);
        var fazenda = await fazendaService.CreateAsync(new CreateFazendaRequest(agricultor.Id, p.Fazenda, areaFazenda,
            new LocalizacaoRequest(local.Provincia, local.Municipio, null, "Lavra de demonstração", local.Lat, local.Lon, 15, OrigemCoordenadas.Gps)), ct);
        var parcela = await parcelaService.CreateAsync(new CreateParcelaRequest(fazenda.Id, p.Parcela, p.Cultura, p.AreaParcela), ct);
        return (agricultor.Id, fazenda.Id, parcela);
    }

    /// <summary>Apólice já activa (sem passar pela elegibilidade), adesão e activação 3 dias depois da sementeira.</summary>
    private async Task<(Apolice Apolice, EstacaoMeteorologica Estacao)> CriarApoliceActivaAsync(
        ParcelaResponse parcela, ProdutoSeguro produto, Local local, DateOnly sementeira, CancellationToken ct)
    {
        var estacao = await estacaoRepository.GetByNomeAsync(local.Estacao, ct)
            ?? throw new DomainException($"Estação {local.Estacao} em falta.");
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
        return (apolice, estacao);
    }

    /// <summary>Apaga as leituras simuladas da janela e grava as novas. Leituras reais (não simuladas) ficam como estão.</summary>
    private async Task CarregarChuvaAsync(Guid estacaoId, DateOnly de, DateOnly ate, IReadOnlyDictionary<DateOnly, decimal> chuva, CancellationToken ct)
    {
        await observacaoRepository.DeleteSimuladasAsync(estacaoId, de, ate, ct);
        var reais = (await observacaoRepository.ListAsync(estacaoId, de, ate, ct)).Select(o => o.Data).ToHashSet();
        foreach (var (data, mm) in chuva.Where(c => !reais.Contains(c.Key)))
            await observacaoRepository.AddAsync(new ObservacaoChuva
            {
                EstacaoId = estacaoId, Data = data, Milimetros = mm, Fonte = FonteDados.Simulada,
                RecebidoEm = clock.ParaUtc(data, new TimeOnly(18, 0))
            }, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Paga (simulação) uma indemnização autorizada da carteira, como faria o funcionário.</summary>
    private async Task PagarDemoAsync(Apolice apolice, CancellationToken ct)
    {
        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
        if (indemnizacao is not { Estado: EstadoIndemnizacao.Autorizada })
            return;
        indemnizacao.Estado = EstadoIndemnizacao.PagaSimulada;
        indemnizacao.PagoEm = clock.AgoraUtc;
        await notificacaoService.NotificarAsync(apolice, TipoNotificacao.Indemnizacao,
            $"Recebeu {indemnizacao.ValorCalculado.ToValor()} AOA (pagamento simulado)",
            $"Recebeu {indemnizacao.ValorCalculado.ToValor()} AOA (pagamento simulado) da apólice {apolice.Numero}. {indemnizacao.Explicacao}", ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ConfirmarPagamentoSimulado, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Carteira demo: pagamento simulado de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static void Adicionar(Dictionary<DateOnly, decimal> chuva, DateOnly inicio, IReadOnlyList<decimal> serie)
    {
        for (var i = 0; i < serie.Count; i++)
            chuva[inicio.AddDays(i)] = serie[i];
    }

    /// <summary>
    /// Série determinística de <paramref name="dias"/> leituras que soma exactamente <paramref name="total"/> mm:
    /// chove um dia em cada três, o resto é distribuído a partir do primeiro dia de chuva.
    /// </summary>
    public static IReadOnlyList<decimal> SerieComTotal(int total, int dias)
    {
        var serie = new decimal[dias];
        if (dias == 0 || total <= 0)
            return serie;
        var chuvosos = Enumerable.Range(0, dias).Where(i => i % 3 == 1).ToList();
        if (chuvosos.Count == 0)
            chuvosos = [0];
        var baseMm = total / chuvosos.Count;
        var resto = total % chuvosos.Count;
        for (var k = 0; k < chuvosos.Count; k++)
            serie[chuvosos[k]] = baseMm + (k < resto ? 1 : 0);
        return serie;
    }
}
