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
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Subscrição (P4). Regras: produto publicado (versão activa), campanha aberta (prazo de adesão da cotação), capital dentro de
/// CAPITAL_MIN_AOA–CAPITAL_MAX_AOA, sem apólice sobreposta na parcela, campanha e cultura, proposta válida COTACAO_VALIDADE_DIAS.
/// Aceitar não cobra; emitir só com prémio Confirmado; uma proposta dá no máximo uma apólice (índice único em apolices.PropostaId).
/// Cobertura por província (P1g): a proposta só se cria onde o estado de cobertura chega ao mínimo (ZONA_SEM_COBERTURA,
/// ZONA_SO_GRELHA, ESTACAO_FORA_DO_RAIO). TODO(P1g): municípios e polígonos dos limites novos.
/// </summary>
public class PropostaService(
    IPropostaRepository repository,
    ICotacaoService cotacaoService,
    IFonteChuvaService fonteChuvaService,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IParametroActuarialRepository parametroRepository,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null,
    IAcessoDadosService? acesso = null,
    ICoberturaService? cobertura = null,
    IAccoesDisponiveis? accoes = null,
    IGeradorReferencias? gerador = null,
    IVistoriaPropostaService? vistorias = null,
    IAgenteSistema? agente = null) : IPropostaService
{
    public const string NaoElegivel = "PROPOSTA_NAO_ELEGIVEL";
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
        var interna = await cotacaoService.CotarAsync(
            new CreateCotacaoRequest(request.ParcelaId, request.DataSementeira, request.Capital, request.ParcelaCulturaId, request.Cultura,
                request.ProdutoId), ct);
        var c = interna.Resposta;
        // Fecho T6: a cobertura primeiro (a cotação já a conta na elegibilidade), para a recusa trazer o código da zona e 422.
        if (cobertura is not null && interna.Local is { } local && await cobertura.VerificarAsync(local, ct) is { Cumpre: false } v)
            throw new RegraNegocioException(v.Codigo!, v.Mensagem, // 422 (fecho T6)
                new Dictionary<string, string[]> { ["cobertura"] = [$"{v.Codigo}: {v.Mensagem}", .. v.OQueFalta.Select(f => $"Falta: {f}")] });
        if (!c.Elegivel)
            throw new ValidacaoException(NaoElegivel, "A parcela não é elegível para esta proposta.",
                new Dictionary<string, string[]> { ["elegibilidade"] = [.. c.MotivosRecusa] });
        var produto = interna.Produto!;
        if (!produto.Activo)
            throw new ConflitoException(ProdutoNaoPublicado, $"A versão {produto.Versao} de {produto.Nome} já não está publicada.");

        var hoje = clock.Hoje;
        var p = await LeitorParametros.ObterAsync(parametroRepository,
            [CodigosParametros.CapitalMinAoa, CodigosParametros.CapitalMaxAoa, CodigosParametros.CotacaoValidadeDias], hoje, ct);
        decimal min = p[CodigosParametros.CapitalMinAoa].Valor, max = p[CodigosParametros.CapitalMaxAoa].Valor;
        if (c.Capital < min || c.Capital > max)
            throw new ValidacaoException(CapitalForaDosLimites, "capital",
                $"O capital de {c.Capital.ToValor()} AOA tem de ficar entre {min.ToValor()} e {max.ToValor()} AOA.");
        if (await repository.ExisteApoliceSobrepostaAsync(c.ParcelaId, interna.Cultura.Campanha, interna.Cultura.Cultura, ct))
            throw new ConflitoException(ApoliceSobreposta,
                $"Já há uma apólice de {interna.Cultura.Cultura.GetDescription()} nesta parcela na campanha {interna.Cultura.Campanha}.");

        // A célula da grelha só passa a existir na BD quando alguém pede proposta (a cotação não grava nada).
        var fonte = interna.Fonte is not null ? await fonteChuvaService.GarantirAsync(interna.Fonte, ct) : null;
        var usados = parametrosActuariais is null ? [] : await parametrosActuariais.EmVigorAsync(CodigosParaFotografar(produto), ct);
        var proposta = new Proposta
        {
            ParcelaId = c.ParcelaId,
            ParcelaCulturaId = interna.Cultura.ParcelaCulturaId,
            Cultura = interna.Cultura.Cultura,
            Campanha = interna.Cultura.Campanha,
            ProdutoId = produto.Id,
            ProdutoVersao = produto.Versao,
            EstacaoId = fonte?.Id ?? c.Estacao?.Id,
            FonteTipo = interna.Fonte?.Tipo,
            DistanciaFonteKm = interna.Fonte?.DistanciaKm,
            LocalizacaoAproximada = interna.Fonte?.LocalizacaoAproximada ?? false,
            RegiaoCodigo = interna.Fonte?.RegiaoCodigo,
            DataSementeira = c.DataSementeira,
            Capital = c.Capital,
            PremioPuro = c.Premio!.Puro,
            Margem = c.Premio.Margem,
            Imposto = c.Premio.Imposto,
            PremioTotal = c.Premio.Total,
            PremioPassosJson = JsonSerializer.Serialize(c.Premio.Passos, Json),
            Estado = EstadoProposta.Cotada,
            CotadaEm = hoje,
            ExpiraEm = hoje.AddDays((int)p[CodigosParametros.CotacaoValidadeDias].Valor),
            SnapshotRegrasJson = SnapshotRegras.Criar(produto, usados, clock.AgoraUtc).ToJson(),
            CriadaPor = actor.Nome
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

        var ano = clock.Hoje.Year;
        var apolice = new Apolice
        {
            Numero = $"NS-{ano}-{await repository.ContarNumerosSequenciaisAsync(ano, ct) + 1:D6}",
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
            SnapshotRegrasJson = proposta.SnapshotRegrasJson
        };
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

        var produto = await produtoRepository.GetByIdAsync(proposta.ProdutoId, ct);
        var estacao = proposta.EstacaoId is { } e ? await estacaoRepository.GetByIdAsync(e, ct) : null;
        if (produto is not null && estacao is not null)
            await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceActiva, MensagensNotificacao.TituloApoliceActiva,
                MensagensNotificacao.ApoliceActiva(apolice, produto, estacao), ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ApoliceMapper.ToResponse(apolice, clock);
    }

    /// <summary>Prémio sempre; no excesso de chuva também o gatilho e a saída (o evento lê-os da fotografia da apólice).</summary>
    internal static IReadOnlyList<string> CodigosParaFotografar(ProdutoSeguro produto) =>
        produto.Risco == RiscoCoberto.ExcessoChuva ? [.. CodigosParametros.Premio, .. CodigosParametros.Excesso] : CodigosParametros.Premio;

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

    internal static string Condicoes(Proposta p) =>
        $"Capital seguro {p.Capital.ToValor()} AOA; prémio {p.PremioTotal.ToValor()} AOA; produto versão {p.ProdutoVersao}; " +
        $"campanha {p.Campanha}; sementeira {p.DataSementeira:yyyy-MM-dd}. " +
        "O seguro paga conforme a chuva medida na fonte indicada, e não a chuva na sua lavra (risco de base). " +
        "Depois de aceitar, um inspector da NOSSA visita a fazenda para validar os dados. " +
        "Aceitar estas condições não é um pagamento: a apólice só é emitida depois de a vistoria ser aprovada e o prémio recebido.";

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
            Vistoria = vistoria,
            ProximasAccoes = accoes?.DaProposta(p, pagamento?.Estado == EstadoPagamentoPremio.Confirmado, vistoria?.Estado) ?? []
        };
    }
}
