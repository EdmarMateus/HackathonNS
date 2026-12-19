using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Subscrição (Anexo A.4). A proposta fixa as condições da simulação (CondicoesApolice); aceitar não cobra; a apólice só é emitida se
/// todas as condições de A.4 forem verdadeiras nesse momento, e copia as condições da proposta. Uma proposta dá no máximo uma apólice.
/// Capital dentro de CAPITAL_MIN_AOA–CAPITAL_MAX_AOA, sem apólice sobreposta na parcela, campanha e cultura.
/// </summary>
public class PropostaService(
    IPropostaRepository repository,
    ICotacaoService cotacaoService,
    IFonteChuvaService fonteChuvaService,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IParametroActuarialRepository parametroRepository,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null,
    IAcessoDadosService? acesso = null,
    IAccoesDisponiveis? accoes = null,
    IGeradorReferencias? gerador = null,
    IVistoriaPropostaService? vistorias = null,
    IAgenteSistema? agente = null,
    IDataSubscricao? data = null) : IPropostaService
{
    public const string NaoElegivel = "PROPOSTA_NAO_ELEGIVEL";
    public const string CondicoesPorCumprir = "CONDICOES_DE_SUBSCRICAO";
    public const string ProdutoNaoPublicado = "PRODUTO_NAO_PUBLICADO";
    public const string CapitalForaDosLimites = "CAPITAL_FORA_DOS_LIMITES";
    public const string ApoliceSobreposta = "APOLICE_SOBREPOSTA";
    public const string CotacaoExpirada = "COTACAO_EXPIRADA";
    public const string CondicoesNaoAceites = "CONDICOES_NAO_ACEITES";
    public const string EstadoInvalido = "PROPOSTA_ESTADO_INVALIDO";
    public const string PremioNaoConfirmado = "PREMIO_NAO_CONFIRMADO";
    public const string JaEmitida = "PROPOSTA_JA_EMITIDA";
    public const string VistoriaPorAprovar = "VISTORIA_POR_APROVAR";

    /// <summary>A demonstração automática (agente Sistema) salta a vistoria: não há ninguém para visitar a fazenda.</summary>
    private bool ComVistoria => vistorias is not null && agente?.Activo != true;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<PropostaResponse> CreateAsync(CreatePropostaRequest request, CancellationToken ct)
    {
        if (acesso is not null) await acesso.ExigirAsync(RecursoProtegido.Parcela, request.ParcelaId, ct);
        var interna = await cotacaoService.CotarAsync(new CreateCotacaoRequest(request.ParcelaId, request.Capital, request.ParcelaCulturaId,
            request.Cultura, request.ProdutoId, request.FonteAgua, request.Alternativa), ct);
        var c = interna.Resposta;
        if (!c.Elegivel || interna.Condicoes is not { } condicoes || interna.Produto is not { } produto)
            throw new RegraNegocioException(NaoElegivel, $"Não é possível fazer este seguro. {string.Join(" ", c.MotivosRecusa)}".TrimEnd(), Motivos(c.Condicoes, c.MotivosRecusa));
        var premio = condicoes.Premio;

        var hoje = clock.Hoje;
        var p = await LeitorParametros.ObterAsync(parametroRepository,
            [CodigosParametros.CapitalMinAoa, CodigosParametros.CapitalMaxAoa, CodigosParametros.CotacaoValidadeDias], hoje, ct);
        decimal min = p[CodigosParametros.CapitalMinAoa].Valor, max = p[CodigosParametros.CapitalMaxAoa].Valor;
        if (c.Capital < min || c.Capital > max)
            throw new ValidacaoException(CapitalForaDosLimites, "capital",
                $"O capital de {c.Capital.ToValor()} AOA tem de ficar entre {min.ToValor()} e {max.ToValor()} AOA.");
        if (await repository.ExisteApoliceSobrepostaAsync(c.ParcelaId, condicoes.Campanha, interna.Cultura.Cultura, ct))
            throw new ConflitoException(ApoliceSobreposta,
                $"Já há uma apólice de {interna.Cultura.Cultura.GetDescription()} nesta parcela na campanha {condicoes.Campanha}.");

        // A célula da grelha só passa a existir na BD quando alguém pede proposta.
        var r = condicoes.Referencia;
        var fonte = r.EhEstacao ? await estacaoRepository.GetByCodigoAsync(r.Codigo, ct) ?? await CriarEstacaoAsync(r, ct)
            : await fonteChuvaService.GarantirCelulaAsync(r.Codigo, r.Provincia, ct);
        var usados = interna.Parametros;
        var proposta = new Proposta
        {
            Referencia = data?.Demonstracao == true ? MarcaDemo.Proposta + MarcaDemo.NovoCodigo() : null,
            ParcelaId = c.ParcelaId,
            ParcelaCulturaId = interna.Cultura.ParcelaCulturaId,
            Cultura = interna.Cultura.Cultura,
            Campanha = condicoes.Campanha,
            ProdutoId = produto.Id,
            ProdutoVersao = produto.Versao,
            EstacaoId = fonte.Id,
            FonteTipo = r.Tipo,
            DistanciaFonteKm = r.DistanciaKm,
            RegiaoCodigo = Domain.Catalogos.CatalogoProvincias.Obter(r.Provincia).RegiaoCodigo,
            DataSementeira = condicoes.PeriodoInicio, // o período é fixo por região: a data de sementeira já não conta
            Capital = c.Capital,
            PremioPuro = premio.PremioPuro,
            Margem = premio.APagar - premio.PremioPuro - premio.Impostos,
            Imposto = premio.Impostos,
            PremioTotal = premio.APagar,
            PremioPassosJson = JsonSerializer.Serialize(premio.Passos, Json),
            Estado = EstadoProposta.Cotada,
            CotadaEm = hoje,
            ExpiraEm = hoje.AddDays((int)p[CodigosParametros.CotacaoValidadeDias].Valor),
            SnapshotRegrasJson = SnapshotRegras.Criar(produto, usados, clock.AgoraUtc).ToJson(),
            CriadaPor = actor.Nome,
            PeriodoInicio = condicoes.PeriodoInicio,
            PeriodoFim = condicoes.PeriodoFim,
            NormalMm = condicoes.NormalMm,
            CelulaCodigo = condicoes.Parcela.CelulaCodigo,
            ProvinciaRisco = condicoes.Parcela.Provincia,
            CondicoesJson = condicoes.ToJson()
        };
        await repository.AddAsync(proposta, ct);
        if (parametrosActuariais is not null)
            await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Simulacao, proposta.Id, usados, null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CriarProposta, EntidadesAuditoria.Proposta, proposta.Id,
            $"Estado: — → {proposta.Estado}. Capital {proposta.Capital.ToValor()} AOA, prémio {proposta.PremioTotal.ToValor()} AOA, " +
            $"produto v{proposta.ProdutoVersao}, válida até {proposta.ExpiraEm:yyyy-MM-dd}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(proposta, ct);
    }

    public async Task<PropostaResponse> GetAsync(Guid id, CancellationToken ct) => await ToResponseAsync(await ObterAsync(id, ct), ct);

    public async Task<IReadOnlyList<PropostaResponse>> ListAsync(CancellationToken ct)
    {
        var agricultor = actor.Perfil == PerfilActor.Agricultor ? actor.AgricultorId ?? Guid.Empty : (Guid?)null;
        var r = new List<PropostaResponse>();
        foreach (var p in await repository.ListAsync(agricultor, ct)) r.Add(await ToResponseAsync(p, ct));
        return r;
    }

    public async Task<PropostaResponse> AceitarAsync(Guid id, AceitarPropostaRequest request, CancellationToken ct)
    {
        var proposta = await ObterAsync(id, ct);
        if (!request.AceitoCondicoes)
            throw new ValidacaoException(CondicoesNaoAceites, "aceitoCondicoes", "Para continuar tem de aceitar as condições.");
        if (proposta.Estado != EstadoProposta.Cotada)
        {
            if (proposta.Estado is EstadoProposta.Aceite or EstadoProposta.PremioPendente or EstadoProposta.ProntaAEmitir or EstadoProposta.Emitida)
                return await ToResponseAsync(proposta, ct); // já aceite: repetir não muda nada
            throw new ConflitoException(EstadoInvalido, $"A proposta está {proposta.Estado.GetDescription()}: não pode ser aceite.");
        }
        await ExigirNaoExpiradaAsync(proposta, ct);

        var texto = Condicoes(proposta);
        await repository.AddAceitacaoAsync(new AceitacaoCondicoes
        {
            PropostaId = proposta.Id, TextoCondicoes = texto, HashCondicoes = Hash(texto), AceitePor = actor.Nome, AceiteEm = clock.AgoraUtc
        }, ct);
        await MudarEstadoAsync(proposta, EstadoProposta.Aceite, AccoesAuditoria.AceitarCondicoes, "Condições aceites (ainda sem cobrança).", ct);
        if (ComVistoria) await vistorias!.AvisarAceitacaoAsync(proposta, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(proposta, ct);
    }

    public async Task<PagamentoPremioResponse> PedirPagamentoAsync(Guid id, CancellationToken ct)
    {
        var proposta = await ObterAsync(id, ct);
        if (await repository.GetPagamentoActivoAsync(proposta.Id, ct) is { } existente)
            return ToResponse(existente); // pagamento duplicado: devolve o mesmo
        if (proposta.Estado != EstadoProposta.Aceite)
            throw new ConflitoException(EstadoInvalido,
                $"A proposta está {proposta.Estado.GetDescription()}: aceite primeiro as condições.");
        if (ComVistoria && (await vistorias!.ObterAsync(proposta, ct))?.Estado is var vistoria and not EstadoVistoria.Aprovada)
            throw new ConflitoException(VistoriaPorAprovar,
                $"O prémio só se paga depois de o inspector validar os dados na fazenda ({vistoria?.GetDescription() ?? "por atribuir"}).");
        await ExigirNaoExpiradaAsync(proposta, ct);

        var pagamento = new PagamentoPremio
        {
            PropostaId = proposta.Id, Valor = proposta.PremioTotal, Estado = EstadoPagamentoPremio.Pendente,
            Referencia = $"SIM-{Guid.NewGuid():N}"[..16].ToUpperInvariant(), Simulado = true, PedidoEm = clock.AgoraUtc
        };
        // A6: referência de pagamento de 9 dígitos (simulada), única pelo contador sem condições de corrida.
        if (gerador is not null)
            pagamento.ReferenciaPagamento = Domain.Regras.FormatoReferencia.ReferenciaPagamentoPremio(
                await gerador.ProximoAsync(Domain.Regras.FormatoReferencia.PagamentoPremio.Tipo, 0, 0, ct));
        await repository.AddPagamentoAsync(pagamento, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.PedirPagamentoPremio, EntidadesAuditoria.PagamentoPremio, pagamento.Id,
            $"Estado: — → {pagamento.Estado}. Prémio {pagamento.Valor.ToValor()} AOA, referência {pagamento.Referencia} (simulação).", ct);
        await MudarEstadoAsync(proposta, EstadoProposta.PremioPendente, AccoesAuditoria.PedirPagamentoPremio, $"Pagamento {pagamento.Referencia} pedido.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(pagamento);
    }

    public async Task<PagamentoPremioResponse> SimularConfirmacaoAsync(Guid pagamentoId, CancellationToken ct)
    {
        var pagamento = await repository.GetPagamentoAsync(pagamentoId, ct) ?? throw new NotFoundException("Pagamento não encontrado.");
        var proposta = await ObterAsync(pagamento.PropostaId, ct);
        if (pagamento.Estado == EstadoPagamentoPremio.Confirmado)
            return ToResponse(pagamento);
        if (pagamento.Estado != EstadoPagamentoPremio.Pendente)
            throw new ConflitoException(EstadoInvalido, $"O pagamento está {pagamento.Estado.GetDescription()}.");

        pagamento.Estado = EstadoPagamentoPremio.Confirmado;
        pagamento.ConfirmadoEm = clock.AgoraUtc;
        pagamento.ConfirmadoPor = actor.Nome;
        await auditoria.RegistarAsync(AccoesAuditoria.ConfirmarPagamentoPremio, EntidadesAuditoria.PagamentoPremio, pagamento.Id,
            $"Estado: {EstadoPagamentoPremio.Pendente} → {EstadoPagamentoPremio.Confirmado}. Pagamento recebido (simulação): {pagamento.Valor.ToValor()} AOA.", ct);
        if (proposta.Estado == EstadoProposta.PremioPendente)
            await MudarEstadoAsync(proposta, EstadoProposta.ProntaAEmitir, AccoesAuditoria.ConfirmarPagamentoPremio, "Prémio confirmado.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(pagamento);
    }

    public async Task<ApoliceResponse> EmitirAsync(Guid id, CancellationToken ct)
    {
        var proposta = await ObterAsync(id, ct);
        if (proposta.Estado == EstadoProposta.Emitida || await repository.GetApoliceByPropostaAsync(proposta.Id, ct) is not null)
            throw new ConflitoException(JaEmitida, "Esta proposta já deu origem a uma apólice: não se emite duas vezes.");
        var pagamento = await repository.GetPagamentoActivoAsync(proposta.Id, ct);
        if (proposta.Estado != EstadoProposta.ProntaAEmitir || pagamento?.Estado != EstadoPagamentoPremio.Confirmado)
            throw new ConflitoException(PremioNaoConfirmado,
                $"A apólice só é emitida com o prémio confirmado (proposta {proposta.Estado.GetDescription()}, pagamento {pagamento?.Estado.GetDescription() ?? "não pedido"}).");
        if (await repository.ExisteApoliceSobrepostaAsync(proposta.ParcelaId, proposta.Campanha, proposta.Cultura, ct))
        {
            proposta.MotivoRecusa = "Entretanto foi emitida outra apólice para a mesma parcela, campanha e cultura.";
            await MudarEstadoAsync(proposta, EstadoProposta.Recusada, AccoesAuditoria.RecusarProposta, proposta.MotivoRecusa, ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw new ConflitoException(ApoliceSobreposta, proposta.MotivoRecusa);
        }

        var rever = await cotacaoService.ReverAsync(proposta, await repository.GetAceitacaoAsync(proposta.Id, ct) is not null, true, ct);
        if (CondicoesSubscricao.Falhas(rever) is { Count: > 0 } falhas)
            throw new RegraNegocioException(CondicoesPorCumprir, $"A apólice não pode ser emitida. {string.Join(" ", falhas.Select(f => f.Mensagem))}",
                Motivos(rever, falhas.Select(f => f.Mensagem)));

        var ano = clock.Hoje.Year;
        var apolice = new Apolice
        {
            Numero = MarcaDemo.EhProposta(proposta.Referencia) ? $"{MarcaDemo.Apolice}{ano}-{MarcaDemo.NovoCodigo()}"
                : $"NS-{ano}-{await repository.UltimoNumeroSequencialAsync(ano, ct) + 1:D6}",
            PropostaId = proposta.Id,
            ParcelaId = proposta.ParcelaId,
            ProdutoId = proposta.ProdutoId,
            EstacaoId = proposta.EstacaoId,
            ParcelaCulturaId = proposta.ParcelaCulturaId,
            Cultura = proposta.Cultura,
            FonteTipo = proposta.FonteTipo,
            DistanciaFonteKm = proposta.DistanciaFonteKm,
            LocalizacaoAproximada = proposta.LocalizacaoAproximada,
            RegiaoCodigo = proposta.RegiaoCodigo,
            Capital = proposta.Capital,
            DataSementeira = proposta.DataSementeira,
            Estado = EstadoApolice.Activa,
            PremioPuro = proposta.PremioPuro,
            Margem = proposta.Margem,
            Imposto = proposta.Imposto,
            PremioTotal = proposta.PremioTotal,
            DataAdesao = clock.AgoraUtc,
            DataActivacao = clock.AgoraUtc,
            SnapshotRegrasJson = proposta.SnapshotRegrasJson,
            PeriodoInicio = proposta.PeriodoInicio,
            PeriodoFim = proposta.PeriodoFim,
            NormalMm = proposta.NormalMm,
            CelulaCodigo = proposta.CelulaCodigo,
            ProvinciaRisco = proposta.ProvinciaRisco,
            CondicoesJson = proposta.CondicoesJson
        };
        if (MarcaDemo.EhApolice(apolice.Numero)) apolice.Referencia = $"AGP-{apolice.Numero}";
        await repository.AddApoliceAsync(apolice, ct);
        if (parametrosActuariais is not null)
        {
            var fotografados = SnapshotRegras.Ler(proposta.SnapshotRegrasJson).Parametros.Select(x => x.Codigo);
            await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Apolice, apolice.Id,
                await parametrosActuariais.EmVigorAsync(fotografados, ct), null, ct);
        }
        proposta.ApoliceId = apolice.Id;
        await MudarEstadoAsync(proposta, EstadoProposta.Emitida, AccoesAuditoria.EmitirApolice, $"Apólice {apolice.Numero} emitida.", ct);
        await auditoria.RegistarAsync(AccoesAuditoria.EmitirApolice, EntidadesAuditoria.Apolice, apolice.Id,
            $"Estado: — → {apolice.Estado}. Apólice {apolice.Numero} emitida da proposta {proposta.Id} (pagamento {pagamento.Referencia}).", ct);

        if (CondicoesApolice.Ler(apolice.CondicoesJson) is { } digital)
            await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceActiva, MensagensNotificacao.TituloApoliceActiva,
                MensagensNotificacao.ApoliceActiva(apolice, digital), ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ApoliceMapper.ToResponse(apolice, clock);
    }

    /// <summary>As falhas por código (ex.: "REVISAO_TECNICA": ["…"]); sem códigos, os textos todos juntos.</summary>
    private static Dictionary<string, string[]> Motivos(IEnumerable<CondicaoSubscricao> condicoes, IEnumerable<string> textos)
    {
        var d = CondicoesSubscricao.Falhas(condicoes).GroupBy(c => c.Codigo).ToDictionary(g => g.Key, g => g.Select(c => c.Mensagem).ToArray());
        return d.Count > 0 ? d : new() { ["elegibilidade"] = [.. textos] };
    }

    private async Task<EstacaoMeteorologica> CriarEstacaoAsync(ReferenciaClima r, CancellationToken ct)
    {
        var e = new EstacaoMeteorologica
        {
            Nome = r.Nome, Codigo = r.Codigo, Provincia = r.Provincia, Latitude = r.Latitude, Longitude = r.Longitude, Altitude = r.Altitude, Fonte = OrigemDados.Inamet
        };
        await estacaoRepository.AddAsync(e, ct);
        return e;
    }

    private async Task<Proposta> ObterAsync(Guid id, CancellationToken ct)
    {
        var proposta = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Proposta não encontrada.");
        if (acesso is not null) await acesso.ExigirAsync(RecursoProtegido.Parcela, proposta.ParcelaId, ct);
        return proposta;
    }

    /// <summary>Proposta fora do prazo: fica Expirada (gravado) e volta à revisão — é preciso pedir nova proposta.</summary>
    private async Task ExigirNaoExpiradaAsync(Proposta proposta, CancellationToken ct)
    {
        if (clock.Hoje <= proposta.ExpiraEm) return;
        await MudarEstadoAsync(proposta, EstadoProposta.Expirada, AccoesAuditoria.ExpirarProposta, $"Expirou em {proposta.ExpiraEm:yyyy-MM-dd}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        throw new ConflitoException(CotacaoExpirada,
            $"A cotação expirou em {proposta.ExpiraEm.ToData()}. Peça nova proposta para rever o prémio e as condições.");
    }

    private async Task MudarEstadoAsync(Proposta proposta, EstadoProposta novo, string accao, string detalhe, CancellationToken ct)
    {
        var antes = proposta.Estado;
        proposta.Estado = novo;
        await auditoria.RegistarAsync(accao, EntidadesAuditoria.Proposta, proposta.Id, $"Estado: {antes} → {novo}. {detalhe}", ct);
    }

    internal static string Condicoes(Proposta p)
    {
        var resumo = $"Capital seguro {p.Capital.ToValor()} Kz; prémio {p.PremioTotal.ToValor()} Kz; produto versão {p.ProdutoVersao}; campanha {p.Campanha}. ";
        if (CondicoesApolice.Ler(p.CondicoesJson) is { } c)
            resumo += $"Cobertura de {c.PeriodoInicio.ToData()} a {c.PeriodoFim.ToData()}. Chuva medida em: {c.Referencia.Nome}. Normal do período: {c.NormalMm.ToMm()}. " +
                      string.Join(" ", c.Limites.Select(l => $"{l.Nome}: {(l.Tipo == Domain.Regras.TipoEventoIndice.Seca ? "menos" : "mais")} de {l.LimiteMm.ToMm()} ({l.LimitePct:0.##} % da normal) paga {l.IndemnizacaoPct:0.##} % do capital.")) +
                      $" Confirmação: {c.FonteConfirmacao}. {(c.FonteComparacao is { } fc ? $"Comparação histórica: {fc}. " : "")}{string.Join(" ", c.Contingencia)} ";
        return resumo + "O seguro paga conforme a chuva medida na referência indicada, e não a chuva na sua lavra (risco de base). " +
               "Depois de aceitar, um inspector da NOSSA visita a fazenda para validar os dados. " +
               "Aceitar estas condições não é um pagamento: a apólice só é emitida depois de a vistoria ser aprovada e o prémio recebido.";
    }

    private static string Hash(string texto) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();

    internal static PagamentoPremioResponse ToResponse(PagamentoPremio p) =>
        new(p.Id, p.PropostaId, p.Valor, p.Estado, p.Estado.GetDescription(), p.Referencia, p.Simulado, p.PedidoEm, p.ConfirmadoEm);

    private async Task<PropostaResponse> ToResponseAsync(Proposta p, CancellationToken ct)
    {
        var aceitacao = await repository.GetAceitacaoAsync(p.Id, ct);
        var pagamento = await repository.GetPagamentoActivoAsync(p.Id, ct);
        var vistoria = vistorias is null ? null : await vistorias.ObterAsync(p, ct);
        return new PropostaResponse(p.Id, p.Estado, p.Estado.GetDescription(), p.ParcelaId, p.Cultura, p.Campanha, p.ProdutoId, p.ProdutoVersao,
            p.DataSementeira, p.Capital, p.PremioPuro, p.Margem, p.Imposto, p.PremioTotal,
            JsonSerializer.Deserialize<List<string>>(p.PremioPassosJson, Json) ?? [], p.CotadaEm, p.ExpiraEm, aceitacao?.AceiteEm,
            pagamento is null ? null : ToResponse(pagamento), p.ApoliceId, p.MotivoRecusa, Condicoes(p))
        {
            Avisos = SnapshotRegras.Ler(p.SnapshotRegrasJson).Avisos(),
            Referencia = p.Referencia,
            CondicoesApolice = CondicoesApolice.Ler(p.CondicoesJson),
            Vistoria = vistoria,
            ProximasAccoes = accoes?.DaProposta(p, pagamento?.Estado == EstadoPagamentoPremio.Confirmado, vistoria?.Estado) ?? []
        };
    }
}
