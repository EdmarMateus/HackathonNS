using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Demo;

/// <summary>Cenários do fluxo (Anexo A.5 a A.7): proposta → aceitar → pagar → emitir → evento → pagamento. Todos na Huíla, na mesma estação.</summary>
public enum CenarioFluxo
{
    /// <summary>Campanha 2020/2021 real da estação: seca moderada → todas as condições cumpridas → pago (simulação). Com NDVI normal: alerta de risco de base.</summary>
    Seca = 1,
    /// <summary>Campanha 2019/2020: excesso ligeiro real (paga 25 %); a chuva continua (simulada), sobe para moderado e paga-se só a diferença.</summary>
    ExcessoChuva = 2,
    /// <summary>A fonte de confirmação dá outro nível e fica a mais de 10 pontos → Operador, com caso e missão.</summary>
    Divergencia = 3,
    /// <summary>Campanha 2022/2023 real: chuva dentro do normal → sem evento.</summary>
    SemActivacao = 4,
    /// <summary>O mesmo evento pedido duas vezes → o segundo pedido é ignorado e registado como duplicado.</summary>
    EventoDuplicado = 5,
    /// <summary>Oito dias seguidos sem dados da estação → Operador, com o motivo.</summary>
    FalhaDeDados = 6,
    /// <summary>Houve prejuízo, mas a chuva recebida não chegava ao limite. O agricultor reclama antes da decisão, a NOSSA descobre 8 dias de leituras
    /// erradas e anula-os → Operador decide à mão se paga.</summary>
    PrejuizoAnaliseManual = 7
}

/// <summary>Lavra de demonstração: um quadrado com a área pedida à volta do ponto. Pontos escolhidos em zonas vendáveis (taxa até 12 %).</summary>
public record LocalDemo(Provincia Provincia, string Municipio, double Latitude, double Longitude)
{
    public static readonly LocalDemo Huila = new(Provincia.Huila, "Chipindo", -14.12, 16.43);
    /// <summary>A 1 km da estação INAMET do Dongo.</summary>
    public static readonly LocalDemo Dongo = new(Provincia.Huila, "Dongo", -14.5985, 15.7335);
    public static readonly LocalDemo CuanzaSul = new(Provincia.CuanzaSul, "Cela", -11.40, 15.12);

    public string Quadrado(decimal hectares)
    {
        var lado = Math.Sqrt((double)hectares * 10_000) / 2;
        double dLat = lado / 111_195, dLon = dLat / Math.Cos(Latitude * Math.PI / 180);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{{\"type\":\"Polygon\",\"coordinates\":[[[{Longitude - dLon:0.######},{Latitude - dLat:0.######}],[{Longitude + dLon:0.######},{Latitude - dLat:0.######}],[{Longitude + dLon:0.######},{Latitude + dLat:0.######}],[{Longitude - dLon:0.######},{Latitude + dLat:0.######}],[{Longitude - dLon:0.######},{Latitude - dLat:0.######}]]]}}");
    }
}

public record PessoaDemo(string Nome, string Email, string Nif, string Telefone);

public interface IDemoFluxoService
{
    Task<DemoFluxoResponse> CorrerAsync(CenarioFluxo cenario, CancellationToken ct);
    /// <summary>Cria o agricultor (com conta de pagamento), desenha a lavra e emite a apólice. <paramref name="terminada"/>: da última campanha já acabada,
    /// ou da que começou em <paramref name="anoCampanha"/>.</summary>
    Task<(Guid AgricultorId, Guid PropostaId, ApoliceResponse Apolice)> EmitirAsync(PessoaDemo pessoa, LocalDemo local, decimal hectares, bool terminada, CancellationToken ct,
        int? anoCampanha = null);
    /// <summary>Cria o agricultor (com conta de pagamento validada), a fazenda e a parcela de milho já marcada no mapa.</summary>
    Task<(Guid AgricultorId, ParcelaResponse Parcela)> CriarParcelaAsync(PessoaDemo pessoa, LocalDemo local, decimal hectares, CancellationToken ct);
    /// <summary>Evento final da apólice com uma chuva fictícia igual todos os dias, em % da normal (marcado "demonstracao").</summary>
    Task<EventoSinistroResponse> GerarEventoAsync(ApoliceResponse apolice, decimal indicePct, CancellationToken ct);
}

/// <summary>
/// Corre o fluxo de ponta a ponta com os serviços reais e um agricultor "[DEMO] … · Fluxo …". Usa campanhas passadas reais da estação
/// INAMET do Dongo (a data é simulada); o que for fictício fica dito no evento. Sem essa estação na base, usa uma série fictícia na Huíla.
/// </summary>
public class DemoFluxoService(
    IDadosReferenciaSeeder seeder,
    IDemoRepository demoRepository,
    IAgricultorService agricultorService,
    IFazendaService fazendaService,
    IParcelaService parcelaService,
    IPropostaService propostas,
    IDataSubscricao dataSubscricao,
    IParametroActuarialRepository parametros,
    IEventoSinistroService eventos,
    ISerieIndiceService series,
    IRiscoRepository riscos,
    IDadosQualidadeRepository dadosQualidade,
    IAuditoriaService auditoria,
    IUnitOfWork unitOfWork,
    IClock clock,
    IAgenteSistema? agente = null,
    ICasoRegisto? casoRegisto = null,
    IUtilizadorRepository? utilizadores = null,
    IMissaoRepository? missoes = null) : IDemoFluxoService
{
    /// <summary>Estação dos cenários e o ano em que começa a campanha real de cada um (índices: 2019 152 %, 2020 53 %, 2022 80 %).</summary>
    public const string Estacao = "INAMET-DONGO-VS";
    private static int Ano(CenarioFluxo c) => c switch { CenarioFluxo.ExcessoChuva => 2019, CenarioFluxo.SemActivacao => 2022, _ => 2020 };

    private const decimal ExcessoFinalPct = 165m;
    private const int DiasDeFalha = 8;
    /// <summary>Índice que as leituras erradas davam: entre a seca ligeira (75 %) e o normal, por isso não pagava.</summary>
    private const decimal IndiceRecebidoPct = 80m;

    public async Task<DemoFluxoResponse> CorrerAsync(CenarioFluxo cenario, CancellationToken ct)
    {
        // A7: o que a demonstração cria fica em nome do agente Sistema (isento da separação de funções).
        using var _ = agente?.Activar();
        await seeder.SeedAsync(ct);
        var email = $"demo.fluxo-{cenario.ToString().ToLowerInvariant()}@cadelabs.ao";
        await demoRepository.RemoverAgricultoresDemoAsync([email], ct);

        var local = (await riscos.EstacoesComSerieAsync(ct)).FirstOrDefault(e => e.Codigo == Estacao);
        var (agricultorId, propostaId, apolice) = await EmitirAsync(new($"{MarcaDemo.AgricultorCaso}{cenario}", email, $"DEMOF{(int)cenario:000}", $"92300010{(int)cenario}"),
            local is null ? LocalDemo.Huila : LocalDemo.Dongo, 2m, true, ct, local is null ? null : Ano(cenario));
        var c = apolice.Condicoes!;
        var real = local is null ? null : await riscos.SerieDiariaAsync(local.Id, c.PeriodoInicio, c.PeriodoFim, ct);
        // Sem a estação, uma chuva fictícia com o mesmo índice e a confirmação igual.
        var serie = real is { Count: > 0 } ? real : Uniforme(c, cenario switch { CenarioFluxo.ExcessoChuva => ExcessoFinalPct, CenarioFluxo.SemActivacao => 95m, _ => 55m });
        var ficticia = real is not { Count: > 0 };
        var regras = await series.RegrasAsync(ct);
        var fim = c.PeriodoFim.AddDays(regras.ConsolidacaoDias);
        Task<EventoSinistroResponse> Avaliar(SimulacaoEvento s) => eventos.AvaliarAsync(apolice.Id, false, s, ct);
        // Campanha real: só a data é simulada. Sem estação: a série também.
        Task<EventoSinistroResponse> Final() => Avaliar(ficticia ? new(fim, serie, 1m, "chuva fictícia") : new(fim));

        var lista = new List<EventoSinistroResponse>();
        var historia = "";
        switch (cenario)
        {
            case CenarioFluxo.Seca:
                // NDVI normal com seca moderada: assinala o risco de base, sem mudar o valor.
                await dadosQualidade.AddIndiceAsync(new Domain.Entities.IndiceVegetacao
                {
                    IdExterno = $"DEMO-{apolice.ParcelaId:N}", Data = c.PeriodoFim.AddDays(-30), Valor = 0.61m, Anomalia = 0.02m, ResolucaoMetros = 10,
                    Provincia = c.Parcela.Provincia, ParcelaId = apolice.ParcelaId, Fonte = CatalogoFontes.Simulada, RecebidoEm = clock.AgoraUtc
                }, ct);
                await unitOfWork.SaveChangesAsync(ct);
                lista.Add(await PagarAsync(await Final(), ct));
                break;
            case CenarioFluxo.ExcessoChuva:
                var limite = c.Tabela().Excesso.First().LimitePct;
                var passou = DiaEmQuePassa(c, serie, limite);
                var subida = Continuar(c, serie, passou, ExcessoFinalPct);
                lista.Add(await PagarAsync(await Avaliar(ficticia ? new(passou.AddDays(regras.ConsolidacaoDias), serie, 1m, "chuva fictícia") : new(passou.AddDays(regras.ConsolidacaoDias))), ct));
                lista.Add(await PagarAsync(await Avaliar(new(fim, subida, 1m, $"chuva simulada depois de {passou:yyyy-MM-dd}, para o índice subir a {ExcessoFinalPct:0} %")), ct));
                break;
            case CenarioFluxo.Divergencia:
                lista.Add(await Avaliar(new(fim, serie, 1.6m, "a fonte de confirmação é fictícia: 60 % acima da principal")));
                await CasoEMissaoAsync(agricultorId, apolice, lista[0], $"Fontes divergentes no evento {lista[0].Referencia}",
                    "A fonte decisora e a de confirmação não concordam sobre a chuva da janela: é preciso confirmar no campo antes de decidir.",
                    TipoCaso.Outro, OrigemCaso.Sistema, "Sistema", PerfilActor.Sistema, ct);
                break;
            case CenarioFluxo.EventoDuplicado:
                lista.Add(await PagarAsync(await Final(), ct));
                lista.Add(await eventos.GerarAsync(new GerarEventoRequest(apolice.Id), ct)); // o pedido repetido
                break;
            case CenarioFluxo.FalhaDeDados:
                var (inicioFalha, comFalha) = SemDias(c, serie);
                lista.Add(await Avaliar(new(fim, comFalha, ficticia ? 1m : null, $"retirados {DiasDeFalha} dias seguidos à série, a partir de {inicioFalha:yyyy-MM-dd}")));
                break;
            case CenarioFluxo.PrejuizoAnaliseManual:
                // A campanha só se decide uma vez (A.5): a reclamação e a correcção das leituras vêm antes da decisão, dentro do prazo de consolidação.
                var (inicioErro, semErro) = SemDias(c, serie);
                var limiteSeca = c.Tabela().Seca.First().LimitePct;
                await dadosQualidade.AddIndiceAsync(new Domain.Entities.IndiceVegetacao
                {
                    IdExterno = $"DEMO-{apolice.ParcelaId:N}", Data = c.PeriodoFim.AddDays(-30), Valor = 0.28m, Anomalia = -0.25m, ResolucaoMetros = 10,
                    Provincia = c.Parcela.Provincia, ParcelaId = apolice.ParcelaId, Fonte = CatalogoFontes.Simulada, RecebidoEm = clock.AgoraUtc
                }, ct);
                await unitOfWork.SaveChangesAsync(ct);
                historia = $"Com as leituras recebidas o índice era {IndiceRecebidoPct:0} % e a seca só paga abaixo de {limiteSeca:0.##} %: não havia indemnização. " +
                    $"O agricultor reclamou da perda. A análise encontrou {DiasDeFalha} dias de leituras erradas, a partir de {inicioErro.ToData()}, e anulou-os.";
                lista.Add(await Avaliar(new(fim, semErro, ficticia ? 1m : null, $"caso simulado. {historia}")));
                await CasoEMissaoAsync(agricultorId, apolice, lista[0], "Perdi a colheita e não há indemnização",
                    $"O milho secou e perdi a maior parte da lavra. {historia} O Operador decide depois da visita ao campo.",
                    TipoCaso.Reclamacao, OrigemCaso.Agricultor, $"{MarcaDemo.AgricultorCaso}{cenario}", PerfilActor.Agricultor, ct);
                break;
            default:
                lista.Add(await Final());
                break;
        }

        var evento = lista[^1];
        var mensagem = $"Cenário {cenario}: apólice {apolice.Numero}, campanha {c.Campanha}. " + (historia.Length > 0 ? historia + " " : "") + string.Join(" ", lista.Select(e =>
            e.Duplicado ? "O segundo pedido foi ignorado e registado como duplicado."
            : $"Índice {e.IndicePct:0.0} %: {e.NivelNome?.ToLowerInvariant() ?? "sem evento"}, {e.EstadoNome.ToLowerInvariant()}{(e.ValorCalculado > 0 ? $", {e.ValorCalculado.ToValor()} Kz" : "")}."));
        await auditoria.RegistarAsync(AccoesAuditoria.CenarioDemo, EntidadesAuditoria.Demo, null, mensagem, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new DemoFluxoResponse(cenario.ToString(), await propostas.GetAsync(propostaId, ct), apolice, evento, mensagem) { Eventos = lista };
    }

    /// <summary>Confirma a ordem de pagamento, se o evento a teve.</summary>
    private async Task<EventoSinistroResponse> PagarAsync(EventoSinistroResponse e, CancellationToken ct) =>
        e.OrdemPagamentoEm is null ? e : await eventos.ConfirmarPagamentoSimuladoAsync(e.Id, ct);

    private static IReadOnlyDictionary<DateOnly, decimal> Uniforme(CondicoesApolice c, decimal pct)
    {
        var dias = c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1;
        return Enumerable.Range(0, dias).ToDictionary(c.PeriodoInicio.AddDays, _ => c.NormalMm * pct / 100m / dias);
    }

    /// <summary>A série sem <see cref="DiasDeFalha"/> dias seguidos a meio do período (em falta não é zero).</summary>
    private static (DateOnly Inicio, IReadOnlyDictionary<DateOnly, decimal> Serie) SemDias(CondicoesApolice c, IReadOnlyDictionary<DateOnly, decimal> serie)
    {
        var inicio = c.PeriodoInicio.AddDays(70);
        return (inicio, serie.Where(x => x.Key < inicio || x.Key >= inicio.AddDays(DiasDeFalha)).ToDictionary(x => x.Key, x => x.Value));
    }

    private static DateOnly DiaEmQuePassa(CondicoesApolice c, IReadOnlyDictionary<DateOnly, decimal> serie, decimal limitePct)
    {
        var soma = 0m;
        foreach (var (d, mm) in serie.OrderBy(x => x.Key))
            if ((soma += mm) > limitePct * c.NormalMm / 100m) return d;
        throw new DomainException($"A série da demonstração não passa {limitePct:0} % da normal.");
    }

    /// <summary>A mesma série até <paramref name="ate"/> e depois o que falta para o índice final, repartido por igual.</summary>
    private static IReadOnlyDictionary<DateOnly, decimal> Continuar(CondicoesApolice c, IReadOnlyDictionary<DateOnly, decimal> serie, DateOnly ate, decimal finalPct)
    {
        var r = serie.Where(x => x.Key <= ate).ToDictionary(x => x.Key, x => x.Value);
        var dias = c.PeriodoFim.DayNumber - ate.DayNumber;
        if (dias <= 0) throw new DomainException("A série da demonstração só passa o limite no último dia.");
        var porDia = (finalPct * c.NormalMm / 100m - r.Values.Sum()) / dias;
        for (var d = ate.AddDays(1); d <= c.PeriodoFim; d = d.AddDays(1)) r[d] = porDia;
        return r;
    }

    public async Task<(Guid AgricultorId, ParcelaResponse Parcela)> CriarParcelaAsync(PessoaDemo pessoa, LocalDemo local, decimal hectares, CancellationToken ct)
    {
        var agricultor = await agricultorService.CreateAsync(new CreateAgricultorRequest(pessoa.Nome, pessoa.Email, pessoa.Nif, pessoa.Telefone), ct);
        await agricultorService.DefinirContaAsync(agricultor.Id, new(TipoContaPagamento.MulticaixaExpress, pessoa.Telefone), ct);
        var fazenda = await fazendaService.CreateAsync(new CreateFazendaRequest(agricultor.Id, "Lavra de demonstração", Math.Max(5m, hectares),
            new LocalizacaoRequest(local.Provincia, local.Municipio, null, "Lavra de demonstração", local.Latitude, local.Longitude, 15, OrigemCoordenadas.Gps)), ct);
        var parcela = await parcelaService.CreateAsync(new CreateParcelaRequest(fazenda.Id, "Parcela de milho", Cultura.Milho, hectares), ct);
        using (var d = JsonDocument.Parse(local.Quadrado(hectares)))
            parcela = await parcelaService.DefinirGeometriaAsync(parcela.Id, new DefinirGeometriaRequest(d.RootElement.Clone()), ct);
        return (agricultor.Id, parcela);
    }

    public async Task<(Guid AgricultorId, Guid PropostaId, ApoliceResponse Apolice)> EmitirAsync(PessoaDemo pessoa, LocalDemo local, decimal hectares, bool terminada,
        CancellationToken ct, int? anoCampanha = null)
    {
        var (agricultorId, parcela) = await CriarParcelaAsync(pessoa, local, hectares, ct);
        using var _ = terminada ? dataSubscricao.Simular(await AntesDaCampanhaAsync(local.Provincia, anoCampanha, ct)) : null;
        var proposta = await propostas.CreateAsync(new CreatePropostaRequest(parcela.Id), ct);
        await propostas.AceitarAsync(proposta.Id, new AceitarPropostaRequest(true), ct);
        var pagamento = await propostas.PedirPagamentoAsync(proposta.Id, ct);
        await propostas.SimularConfirmacaoAsync(pagamento.Id, ct);
        return (agricultorId, proposta.Id, await propostas.EmitirAsync(proposta.Id, ct));
    }

    public async Task<EventoSinistroResponse> GerarEventoAsync(ApoliceResponse apolice, decimal indicePct, CancellationToken ct)
    {
        var c = apolice.Condicoes!;
        var fim = c.PeriodoFim.AddDays((await series.RegrasAsync(ct)).ConsolidacaoDias);
        return await eventos.AvaliarAsync(apolice.Id, false, new(fim, Uniforme(c, indicePct), 1m, "chuva fictícia"), ct);
    }

    /// <summary>Um mês antes do início da campanha pedida, ou da última que já acabou.</summary>
    private async Task<DateOnly> AntesDaCampanhaAsync(Provincia provincia, int? anoCampanha, CancellationToken ct)
    {
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var periodo = regras.Periodo(Cultura.Milho, provincia)!.Value.Periodo;
        var ano = anoCampanha ?? clock.Hoje.Year;
        while (periodo.Datas(ano).Fim >= clock.Hoje) ano--;
        return periodo.Datas(ano).Inicio.AddDays(-30);
    }

    /// <summary>
    /// Painéis: a divergência ou a reclamação abre um caso por triar (prioridade Alta, prazo pela regra) e, se houver um Inspector activo, uma missão de
    /// verificação ligada ao caso e ao evento (Atribuida, com os passos por fazer). Sem Inspector, só o caso.
    /// </summary>
    private async Task CasoEMissaoAsync(Guid agricultorId, ApoliceResponse apolice, EventoSinistroResponse evento, string assunto, string descricao,
        TipoCaso tipo, OrigemCaso origem, string autor, PerfilActor perfil, CancellationToken ct)
    {
        if (casoRegisto is null) return;
        var caso = await casoRegisto.AbrirAsync(agricultorId, apolice.Id, tipo, PrioridadeCaso.Alta, origem, assunto, descricao, autor, perfil, ct);
        caso.AssuntoCodigo = AssuntoCaso.Seca.ToString();
        caso.SubmetidoEm = clock.AgoraUtc;
        caso.PrazoResposta = CasoFluxoService.Prazo(clock.AgoraUtc, caso.Prioridade);
        if (utilizadores is null || missoes is null) return;
        var inspector = (await utilizadores.ListAsync(PerfilUtilizador.Inspector, EstadoUtilizador.Activo, null, 0, 1, ct)).Itens.FirstOrDefault();
        if (inspector is null) return;
        await missoes.AddAsync(new Domain.Entities.Missao
        {
            Tipo = TipoMissao.VerificacaoDeEvento, ParcelaId = apolice.ParcelaId, EventoSinistroId = evento.Id, InspectorId = inspector.Id,
            CasoId = caso.Id, DataLimite = clock.Hoje.AddDays(7), Objectivo = "Confirmar no campo o estado da cultura e a chuva da janela.",
            Instrucoes = $"Processo {caso.Numero}, evento {evento.Referencia}: {assunto}.", CreatedAt = clock.AgoraUtc
        }, ct);
    }
}
