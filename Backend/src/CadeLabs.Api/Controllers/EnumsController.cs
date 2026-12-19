using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Um GET por enum do domínio, em /api/v1/{nomedoenum}: devolve os valores aceites pela API (codigo)
/// e o texto para mostrar (nome). Um enum novo no domínio precisa do seu método aqui; o teste
/// EnumsEndpointTests falha se faltar algum.
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("api/v1")]
[Tags("Enums")]
[Produces("application/json")]
public class EnumsController : ControllerBase
{
    [HttpGet("cultura")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Cultura() => Ok(CatalogoCulturas.Suportadas.ToOpcoes());

    [HttpGet("estadoapolice")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoApolice() => Ok(EnumExtensions.ToOpcoes<EstadoApolice>());

    [HttpGet("estadocalibracao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoCalibracao() => Ok(EnumExtensions.ToOpcoes<EstadoCalibracao>());

    [HttpGet("estadocaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoCaso() => Ok(EnumExtensions.ToOpcoes<EstadoCaso>());

    [HttpGet("estadofonte")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoFonte() => Ok(EnumExtensions.ToOpcoes<EstadoFonte>());

    [HttpGet("estadoindemnizacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoIndemnizacao() => Ok(EnumExtensions.ToOpcoes<EstadoIndemnizacao>());

    [HttpGet("estadoversao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoVersao() => Ok(EnumExtensions.ToOpcoes<EstadoVersao>());

    [HttpGet("granularidade")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Granularidade() => Ok(EnumExtensions.ToOpcoes<Granularidade>());

    [HttpGet("metodocalibracao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> MetodoCalibracao() => Ok(EnumExtensions.ToOpcoes<MetodoCalibracao>());

    [HttpGet("origemcaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> OrigemCaso() => Ok(EnumExtensions.ToOpcoes<OrigemCaso>());

    [HttpGet("origemcoordenadas")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> OrigemCoordenadas() => Ok(EnumExtensions.ToOpcoes<OrigemCoordenadas>());

    [HttpGet("tipofonteagua")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoFonteAgua() => Ok(EnumExtensions.ToOpcoes<TipoFonteAgua>());

    [HttpGet("origemdados")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> OrigemDados() => Ok(EnumExtensions.ToOpcoes<OrigemDados>());

    [HttpGet("papelfonte")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PapelFonte() => Ok(EnumExtensions.ToOpcoes<PapelFonte>());

    [HttpGet("perfilactor")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PerfilActor() => Ok(EnumExtensions.ToOpcoes<PerfilActor>());

    [HttpGet("perfilutilizador")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PerfilUtilizador() => Ok(EnumExtensions.ToOpcoes<PerfilUtilizador>());

    [HttpGet("prioridadecaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PrioridadeCaso() => Ok(EnumExtensions.ToOpcoes<PrioridadeCaso>());

    [HttpGet("provincia")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Provincia() => Ok(CatalogoProvincias.Suportadas.ToOpcoes());

    [HttpGet("qualidadeobservacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> QualidadeObservacao() => Ok(EnumExtensions.ToOpcoes<QualidadeObservacao>());

    [HttpGet("regiaoclimatica")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> RegiaoClimatica() => Ok(EnumExtensions.ToOpcoes<RegiaoClimatica>());

    [HttpGet("tipocaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoCaso() => Ok(EnumExtensions.ToOpcoes<TipoCaso>());

    [HttpGet("tipodecisaocaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoDecisaoCaso() => Ok(EnumExtensions.ToOpcoes<TipoDecisaoCaso>());

    [HttpGet("tipoevento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoEvento() => Ok(EnumExtensions.ToOpcoes<TipoEvento>());

    [HttpGet("tipocontapagamento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoContaPagamento() => Ok(EnumExtensions.ToOpcoes<TipoContaPagamento>());

    [HttpGet("tipoeventocaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoEventoCaso() => Ok(EnumExtensions.ToOpcoes<TipoEventoCaso>());

    [HttpGet("tipoeventoindice")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoEventoIndice() => Ok(EnumExtensions.ToOpcoes<Domain.Regras.TipoEventoIndice>());

    [HttpGet("estadolocalizacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoLocalizacao() => Ok(EnumExtensions.ToOpcoes<EstadoLocalizacao>());

    [HttpGet("tipofontechuva")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoFonteChuva() => Ok(EnumExtensions.ToOpcoes<TipoFonteChuva>());

    [HttpGet("tipofontedados")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoFonteDados() => Ok(EnumExtensions.ToOpcoes<TipoFonteDados>());

    [HttpGet("tipolocalobservacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoLocalObservacao() => Ok(EnumExtensions.ToOpcoes<TipoLocalObservacao>());

    [HttpGet("tiponotificacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoNotificacao() => Ok(EnumExtensions.ToOpcoes<TipoNotificacao>());

    [HttpGet("unidadearea")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> UnidadeArea() => Ok(EnumExtensions.ToOpcoes<UnidadeArea>());

    // Onboarding de fontes (P1d).
    [HttpGet("escopoparametro")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EscopoParametro() => Ok(EnumExtensions.ToOpcoes<EscopoParametro>());

    [HttpGet("estadolocalobservacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoLocalObservacao() => Ok(EnumExtensions.ToOpcoes<EstadoLocalObservacao>());

    [HttpGet("estadolote")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoLote() => Ok(EnumExtensions.ToOpcoes<EstadoLote>());

    [HttpGet("estadopacote")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoPacote() => Ok(EnumExtensions.ToOpcoes<EstadoPacote>());

    [HttpGet("estadomapeamento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoMapeamento() => Ok(EnumExtensions.ToOpcoes<EstadoMapeamento>());

    [HttpGet("estadomargem")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoMargem() => Ok(EnumExtensions.ToOpcoes<EstadoMargem>());

    [HttpGet("estadoparametro")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoParametro() => Ok(EnumExtensions.ToOpcoes<EstadoParametro>());

    [HttpGet("formatomapeamento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> FormatoMapeamento() => Ok(EnumExtensions.ToOpcoes<FormatoMapeamento>());

    [HttpGet("referenciamargem")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> ReferenciaMargem() => Ok(EnumExtensions.ToOpcoes<ReferenciaMargem>());

    [HttpGet("estadotrabalho")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoTrabalho() => Ok(EnumExtensions.ToOpcoes<EstadoTrabalho>());

    [HttpGet("estadoutilizador")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoUtilizador() => Ok(EnumExtensions.ToOpcoes<EstadoUtilizador>());

    [HttpGet("motivorevogacaosessao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> MotivoRevogacaoSessao() => Ok(EnumExtensions.ToOpcoes<MotivoRevogacaoSessao>());

    // Parâmetros justificados (P3a).
    [HttpGet("origemparametro")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> OrigemParametro() => Ok(EnumExtensions.ToOpcoes<OrigemParametro>());

    [HttpGet("tipoentidadeparametro")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoEntidadeParametro() => Ok(EnumExtensions.ToOpcoes<TipoEntidadeParametro>());

    // Subscrição e sinistro (noite: P4 e P6).
    [HttpGet("estadoproposta")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoProposta() => Ok(EnumExtensions.ToOpcoes<EstadoProposta>());

    [HttpGet("estadopagamentopremio")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoPagamentoPremio() => Ok(EnumExtensions.ToOpcoes<EstadoPagamentoPremio>());

    [HttpGet("estadoeventosinistro")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoEventoSinistro() => Ok(EnumExtensions.ToOpcoes<EstadoEventoSinistro>());

    [HttpGet("estadoconsensojanela")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoConsensoJanela() => Ok(EnumExtensions.ToOpcoes<EstadoConsensoJanela>());

    [HttpGet("riscocoberto")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> RiscoCoberto() => Ok(EnumExtensions.ToOpcoes<RiscoCoberto>());

    [HttpGet("estadocobertura")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoCobertura() => Ok(EnumExtensions.ToOpcoes<EstadoCobertura>());

    [HttpGet("nivelzona")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> NivelZona() => Ok(EnumExtensions.ToOpcoes<NivelZona>());

    [HttpGet("tipoeventoseguranca")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoEventoSeguranca() => Ok(EnumExtensions.ToOpcoes<TipoEventoSeguranca>());

    [HttpGet("tipotrabalho")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoTrabalho() => Ok(EnumExtensions.ToOpcoes<TipoTrabalho>());

    // Missões do Inspector (fecho T3).
    [HttpGet("tipomissao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoMissao() => Ok(EnumExtensions.ToOpcoes<TipoMissao>());

    [HttpGet("estadomissao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoMissao() => Ok(EnumExtensions.ToOpcoes<EstadoMissao>());

    [HttpGet("usopermitido")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> UsoPermitido() => Ok(EnumExtensions.ToOpcoes<UsoPermitido>());

    // Fecho dos dados (D3).
    [HttpGet("estadoqualidadeobservacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoQualidadeObservacao() => Ok(EnumExtensions.ToOpcoes<EstadoQualidadeObservacao>());

    [HttpGet("saudedados")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> SaudeDados() => Ok(EnumExtensions.ToOpcoes<SaudeDados>());

    [HttpGet("estadoconflitoobservacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoConflitoObservacao() => Ok(EnumExtensions.ToOpcoes<EstadoConflitoObservacao>());

    [HttpGet("metodopagamento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> MetodoPagamento() => Ok(EnumExtensions.ToOpcoes<MetodoPagamento>());

    [HttpGet("estadocobranca")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoCobranca() => Ok(EnumExtensions.ToOpcoes<EstadoCobranca>());

    [HttpGet("estadocoberturaapolice")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoCoberturaApolice() => Ok(EnumExtensions.ToOpcoes<EstadoCoberturaApolice>());

    [HttpGet("estadopagamentoindemnizacao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoPagamentoIndemnizacao() => Ok(EnumExtensions.ToOpcoes<EstadoPagamentoIndemnizacao>());

    [HttpGet("estadovisita")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoVisita() => Ok(EnumExtensions.ToOpcoes<EstadoVisita>());

    [HttpGet("estadovistoria")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoVistoria() => Ok(EnumExtensions.ToOpcoes<EstadoVistoria>());

    [HttpGet("tipoimpedimento")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> TipoImpedimento() => Ok(EnumExtensions.ToOpcoes<TipoImpedimento>());

    [HttpGet("passomissao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PassoMissao() => Ok(EnumExtensions.ToOpcoes<PassoMissao>());

    [HttpGet("estadopasso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoPasso() => Ok(EnumExtensions.ToOpcoes<EstadoPasso>());

    [HttpGet("estadorelatoriomissao")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> EstadoRelatorioMissao() => Ok(EnumExtensions.ToOpcoes<EstadoRelatorioMissao>());

    [HttpGet("donoanexo")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> DonoAnexo() => Ok(EnumExtensions.ToOpcoes<DonoAnexo>());

    [HttpGet("assuntocaso")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> AssuntoCaso() => Ok(EnumExtensions.ToOpcoes<AssuntoCaso>());

    [HttpGet("prioridadefila")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> PrioridadeFila() => Ok(EnumExtensions.ToOpcoes<PrioridadeFila>());
}
