using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Onboarding;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class OnboardingFonteService(
    IFonteDadosRepository fontes,
    IAtribuicaoFonteRepository atribuicoes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IFicheiroRecebidoRepository ficheiros,
    ILoteImportacaoRepository lotes,
    IMapeamentoFonteRepository mapeamentos,
    IObservacaoService ingestao,
    IAdapterFactory adaptadores,
    IRegistoContratos contratos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesObservacoes opcoesObs,
    OpcoesOnboarding opcoes,
    IUnitOfWork unitOfWork,
    OpcoesImportacao? opcoesImportacao = null) : IOnboardingFonteService
{
    public const string ContratoBruto = "bruto";
    private static readonly JsonSerializerOptions Json = ConfigMapeamento.Json;

    // ---------------------------------------------------------------- lotes ----

    public async Task<LoteResponse> ReceberAsync(Guid fonteId, string nomeFicheiro, byte[] conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "receber um lote de dados");
        if (conteudo.Length == 0) throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "O ficheiro está vazio.");
        if (conteudo.Length > opcoes.MaxBytesPorLote)
            throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro",
                $"O ficheiro tem mais de {opcoes.MaxBytesPorLote} bytes. Formatos grandes (NetCDF, GeoTIFF) passam pelo extractor (tools/extrair_para_canonico.py).");
        var fonte = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var hash = Convert.ToHexString(SHA256.HashData(conteudo)).ToLowerInvariant();
        var existente = await lotes.GetByFonteEHashAsync(fonte.Id, hash, ct);
        if (existente is not null) return await RespostaAsync(existente, fonte, novo: false, ct);

        var nome = string.IsNullOrWhiteSpace(nomeFicheiro) ? "lote" : Path.GetFileName(nomeFicheiro.Trim());
        nome = nome[..Math.Min(nome.Length, 200)];
        LoteImportacao lote = null!;
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            if (!await ficheiros.ExistsByHashAsync(hash, ct))
                await ficheiros.AddAsync(new FicheiroRecebido
                {
                    Hash = hash, Nome = nome, Contrato = ContratoBruto, Conteudo = conteudo, TamanhoBytes = conteudo.LongLength, RecebidoEm = clock.AgoraUtc, RecebidoPor = actor.Nome
                }, ct);
            lote = new LoteImportacao
            {
                FonteDadosId = fonte.Id,
                NomeFicheiro = nome,
                HashSha256 = hash,
                TamanhoBytes = conteudo.Length,
                RecebidoEm = clock.AgoraUtc,
                RecebidoPor = actor.Nome,
                Estado = EstadoLote.EmQuarentena,
                ArmazenamentoRef = $"ficheiros_recebidos/{hash}"
            };
            await lotes.AddAsync(lote, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.ReceberLote, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Antes: não existia. Depois: lote de {fonte.Codigo}, \"{nome}\", {conteudo.Length} bytes, sha256 {hash}, em quarentena. " +
                "Original guardado sem alterações.", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return await RespostaAsync(lote, fonte, novo: true, ct);
    }

    public async Task<IReadOnlyList<LoteResponse>> ListLotesAsync(Guid? fonteId, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var lista = new List<LoteResponse>();
        foreach (var l in await lotes.ListAsync(fonteId, ct))
            lista.Add(await RespostaAsync(l, porFonte[l.FonteDadosId], false, ct, comRelatorio: false));
        return lista;
    }

    public async Task<LoteResponse> GetLoteAsync(Guid id, CancellationToken ct)
    {
        var (lote, fonte) = await LoteAsync(id, ct);
        return await RespostaAsync(lote, fonte, false, ct);
    }

    public async Task<InspeccaoLoteResponse> InspeccionarAsync(Guid id, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "inspeccionar um lote");
        var (lote, fonte) = await LoteAsync(id, ct);
        var bruto = await BrutoAsync(lote, ct);
        var existentes = await LocaisPorCodigoAsync(ct);
        var inspeccao = InspeccaoFicheiro.Inspeccionar(bruto, existentes, opcoes, opcoesObs);

        // Propõe um mapeamento Rascunho; se a última versão da fonte já tem esta configuração, reutiliza-a.
        var configJson = inspeccao.MapeamentoProposto.ParaJson();
        var ultimas = await mapeamentos.ListByFonteAsync(fonte.Id, ct);
        var igual = ultimas.LastOrDefault(m => m.Formato == inspeccao.Formato && Normalizar(m.ConfigJson) == Normalizar(configJson));
        MapeamentoFonte proposto = igual ?? new MapeamentoFonte
        {
            FonteDadosId = fonte.Id,
            Versao = (ultimas.Count == 0 ? 0 : ultimas.Max(m => m.Versao)) + 1,
            Formato = inspeccao.Formato,
            ConfigJson = configJson,
            Estado = EstadoMapeamento.Rascunho,
            CriadoPor = $"{actor.Nome} (proposta da inspecção)"
        };

        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            if (igual is null)
            {
                await mapeamentos.AddAsync(proposto, ct);
                await auditoria.RegistarAsync(AccoesAuditoria.CriarMapeamento, EntidadesAuditoria.MapeamentoFonte, proposto.Id,
                    $"Antes: sem esta versão. Depois: mapeamento v{proposto.Versao} de {fonte.Codigo} ({proposto.Formato.GetDescription()}, rascunho), " +
                    $"proposto pela inspecção do lote {lote.Id}.", ct);
            }
            lote.MapeamentoId ??= proposto.Id;
            lote.RelatorioJson = JsonSerializer.Serialize(new { tipo = "inspeccao", em = clock.AgoraUtc, inspeccao }, Json);
            await auditoria.RegistarAsync(AccoesAuditoria.InspeccionarLote, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Inspecção: {inspeccao.Formato.GetDescription()}, {inspeccao.Linhas} linhas, {inspeccao.NumeroLocais} locais, " +
                $"unidade provável {UnidadeValorJsonConverter.Nomes[inspeccao.UnidadeProvavel]}, mapeamento proposto v{proposto.Versao}. Estado mantém-se: {lote.Estado.GetDescription()}.", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return new InspeccaoLoteResponse(await RespostaAsync(lote, fonte, false, ct, comRelatorio: false), inspeccao, ToResponse(proposto, fonte));
    }

    public async Task<ValidacaoLoteResponse> ValidarAsync(Guid id, Guid? mapeamentoId, CancellationToken ct, AjusteLote? ajuste = null)
    {
        Permissoes.ExigirFuncionario(actor, "validar um lote");
        var (lote, fonte) = await LoteAsync(id, ct);
        if (lote.Estado == EstadoLote.Rejeitado)
            throw new ValidacaoException("LOTE_REJEITADO", "estado", "O lote foi rejeitado.");
        var mapeamento = await MapeamentoParaAsync(lote, fonte, mapeamentoId, ct);
        var (relatorio, _, _) = await ProcessarAsync(lote, fonte, mapeamento, ajuste, ct);

        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var antes = lote.Estado;
            if (lote.Estado != EstadoLote.Aceite)
                lote.Estado = relatorio.PodeAceitar ? EstadoLote.Validado : EstadoLote.EmQuarentena;
            lote.MapeamentoId = mapeamento.Id;
            lote.RelatorioJson = JsonSerializer.Serialize(new { tipo = "validacao", em = clock.AgoraUtc, relatorio }, Json);
            await auditoria.RegistarAsync(AccoesAuditoria.ValidarLote, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Antes: {antes.GetDescription()}. Depois: {lote.Estado.GetDescription()}. Mapeamento v{mapeamento.Versao}. {relatorio.Resumo}", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return new ValidacaoLoteResponse(await RespostaAsync(lote, fonte, false, ct, comRelatorio: false), relatorio);
    }

    public async Task<AceitacaoLoteResponse> AceitarAsync(Guid id, Guid? mapeamentoId, CancellationToken ct, AjusteLote? ajuste = null)
    {
        Permissoes.ExigirFuncionario(actor, "aceitar um lote");
        var (lote, fonte) = await LoteAsync(id, ct);
        // Importação por ficheiro (F2): o ajuste da prévia decide; a prévia expira; aceitar de novo não tem efeito.
        if (lote.AjusteJson is not null)
        {
            if (lote.Estado == EstadoLote.Aceite)
            {
                var relatorioJa = new RelatorioValidacaoLote(lote.MapeamentoId ?? Guid.Empty, 0, FormatoMapeamento.Csv, "", 0, 0, 0, 0, 0, null, null,
                    [], [], 0, 0, true, 0, 0, 0, "Ficheiro já importado para este local: nada mudou.");
                return new AceitacaoLoteResponse(await RespostaAsync(lote, fonte, false, ct, comRelatorio: false), relatorioJa,
                    new IngestaoObservacoesResponse(lote.HashSha256, false, 0, 0, 0, 0, "Ficheiro já importado: nada mudou."), []) { JaImportado = true };
            }
            var horas = opcoesImportacao?.ExpiracaoPreviaHoras ?? 24;
            if (lote.Estado == EstadoLote.Validado && lote.PreviaEm is { } previa && clock.AgoraUtc > previa.AddHours(horas))
                throw new ConflitoException("PREVIA_EXPIRADA",
                    $"A prévia tem mais de {horas} h e já não pode ser aceite. Envie o ficheiro de novo para uma prévia actualizada.");
            if (ajuste is null && mapeamentoId is null)
                ajuste = new AjusteLote(ConfigMapeamento.Ler(lote.AjusteJson, FormatoMapeamento.Csv));
        }
        if (lote.Estado is not (EstadoLote.Validado or EstadoLote.Aceite))
            throw new ValidacaoException("LOTE_NAO_VALIDADO", "estado",
                $"O lote está {lote.Estado.GetDescription().ToLowerInvariant()}: valide-o primeiro (POST /api/v1/lotes/{{id}}/validar).");
        var mapeamento = await MapeamentoParaAsync(lote, fonte, mapeamentoId ?? lote.MapeamentoId, ct);
        var (relatorio, contrato, provincias) = await ProcessarAsync(lote, fonte, mapeamento, ajuste, ct);
        if (!relatorio.PodeAceitar)
            throw new ValidacaoException("LOTE_COM_ERROS", $"O lote tem {relatorio.Erros} erro(s) com o mapeamento v{mapeamento.Versao}: nada foi gravado.",
                relatorio.Verificacoes.Where(v => v.Severidade == Severidade.Erro)
                    .ToDictionary(v => v.Codigo, v => new[] { $"{v.Codigo}: {v.Descricao} ({v.Contagem}×)" }.Concat(v.Exemplos).ToArray()));

        IngestaoObservacoesResponse resultado = null!;
        var criadas = new List<string>();
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            // A fonte entra (ou fica) em sombra: é ingerida e comparada, mas não decide até passar o gate.
            var fonteTracked = (await fontes.GetByIdAsync(fonte.Id, ct))!;
            if (fonteTracked.Estado == EstadoFonte.Quarentena)
            {
                fonteTracked.Estado = EstadoFonte.Sombra;
                await auditoria.RegistarAsync(AccoesAuditoria.AlterarEstadoFonte, EntidadesAuditoria.FonteDados, fonte.Id,
                    $"Antes: {fonte.Codigo} em quarentena. Depois: em sombra. Motivo: lote {lote.Id} aceite.", ct);
            }
            var todas = await atribuicoes.ListAsync(ct);
            foreach (var p in provincias.Values.Distinct().OrderBy(p => p))
            {
                if (todas.Any(a => a.FonteDadosId == fonte.Id && a.Provincia == p)) continue;
                var nova = new AtribuicaoFonte
                {
                    Provincia = p,
                    RegiaoClimatica = CatalogoProvincias.RegiaoClimatica(p),
                    FonteDadosId = fonte.Id,
                    Papel = PapelFonte.Sombra,
                    Prioridade = 1,
                    RegiaoValidada = false
                };
                await atribuicoes.AddAsync(nova, ct);
                criadas.Add($"{p.GetDescription()} ({nova.RegiaoClimatica.GetDescription()}): sombra");
                await auditoria.RegistarAsync(AccoesAuditoria.CriarAtribuicaoFonte, EntidadesAuditoria.AtribuicaoFonte, nova.Id,
                    $"Antes: {fonte.Codigo} sem papel em {p.GetDescription()}. Depois: sombra. Motivo: lote {lote.Id} com locais nesta província.", ct);
            }
            await unitOfWork.SaveChangesAsync(ct);

            resultado = await ingestao.IngerirAsync(contrato, lote.HashSha256, ct,
                new OpcoesIngestao(lote.Id, Seco: false, ProvinciaPorLocal: provincias) { ConflitosEmQuarentena = true });
            var antes = lote.Estado;
            lote.Estado = EstadoLote.Aceite;
            lote.MapeamentoId = mapeamento.Id;
            lote.RelatorioJson = JsonSerializer.Serialize(new { tipo = "aceitacao", em = clock.AgoraUtc, relatorio, ingestao = resultado }, Json);
            await auditoria.RegistarAsync(AccoesAuditoria.AceitarLote, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Antes: {antes.GetDescription()}. Depois: aceite com o mapeamento v{mapeamento.Versao} (versão do conjunto {relatorio.VersaoConjunto}). " +
                $"{resultado.Gravadas} observações gravadas ({resultado.EmFalta} em falta), {resultado.JaExistentes} já existiam, " +
                $"{resultado.LocaisCriados} locais novos por validar. {fonte.Codigo} em sombra nas províncias novas: {(criadas.Count == 0 ? "nenhuma" : string.Join("; ", criadas))}.", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return new AceitacaoLoteResponse(await RespostaAsync(lote, fonte, false, ct, comRelatorio: false), relatorio, resultado, criadas);
    }

    public async Task<LoteResponse> ReverterAsync(Guid id, MotivoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "reverter um lote");
        var motivo = Motivo(request.Motivo);
        var (lote, fonte) = await LoteAsync(id, ct);
        if (lote.Estado != EstadoLote.Aceite)
            throw new ValidacaoException("LOTE_NAO_ACEITE", "estado", $"Só um lote aceite se reverte (este está {lote.Estado.GetDescription().ToLowerInvariant()}).");
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            var apagadas = await observacoes.RemoveByLoteAsync(lote.Id, ct);
            lote.Estado = EstadoLote.Revertido;
            await auditoria.RegistarAsync(AccoesAuditoria.ReverterLote, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Antes: aceite, {apagadas} observações de {fonte.Codigo} deste lote. Depois: revertido, 0 observações (só as deste lote foram apagadas; " +
                $"o original sha256 {lote.HashSha256} continua guardado). Motivo: {motivo}", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return await RespostaAsync(lote, fonte, false, ct);
    }

    public async Task<LoteResponse> RejeitarAsync(Guid id, MotivoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "rejeitar um lote");
        var motivo = Motivo(request.Motivo);
        var (lote, fonte) = await LoteAsync(id, ct);
        if (lote.Estado is EstadoLote.Aceite)
            throw new ValidacaoException("LOTE_ACEITE", "estado", "Um lote aceite reverte-se primeiro (POST /api/v1/lotes/{id}/reverter).");
        if (lote.Estado == EstadoLote.Rejeitado) return await RespostaAsync(lote, fonte, false, ct);
        var antes = lote.Estado;
        lote.Estado = EstadoLote.Rejeitado;
        await auditoria.RegistarAsync(AccoesAuditoria.RejeitarLote, EntidadesAuditoria.LoteImportacao, lote.Id,
            $"Antes: {antes.GetDescription()}. Depois: rejeitado. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await RespostaAsync(lote, fonte, false, ct);
    }

    // ---------------------------------------------------------- mapeamentos ----

    public async Task<MapeamentoResponse> GetMapeamentoAsync(Guid id, CancellationToken ct)
    {
        var m = await mapeamentos.GetByIdAsync(id, ct) ?? throw new NotFoundException("Mapeamento não encontrado.");
        return ToResponse(m, (await fontes.GetByIdAsync(m.FonteDadosId, ct))!);
    }

    public async Task<IReadOnlyList<MapeamentoResponse>> ListMapeamentosAsync(Guid fonteId, CancellationToken ct)
    {
        var fonte = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        return (await mapeamentos.ListByFonteAsync(fonteId, ct)).Select(m => ToResponse(m, fonte)).ToList();
    }

    public async Task<MapeamentoResponse> CorrigirMapeamentoAsync(Guid id, CorrigirMapeamentoRequest r, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "corrigir um mapeamento");
        var motivo = Motivo(r.Motivo);
        var anterior = await mapeamentos.GetByIdAsync(id, ct) ?? throw new NotFoundException("Mapeamento não encontrado.");
        var fonte = (await fontes.GetByIdAsync(anterior.FonteDadosId, ct))!;
        var formato = r.Formato ?? anterior.Formato;
        if (!Enum.IsDefined(formato)) throw new ValidacaoException("FORMATO_INVALIDO", "formato", "Csv, Json ou Canonico.");
        var texto = r.Config is { ValueKind: JsonValueKind.Object } c ? c.GetRawText() : r.ConfigJson ?? anterior.ConfigJson;
        var config = ConfigMapeamento.Ler(texto, formato);
        var estado = r.Estado ?? EstadoMapeamento.Rascunho;
        if (!Enum.IsDefined(estado)) throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Rascunho ou Homologado.");

        var novo = new MapeamentoFonte
        {
            FonteDadosId = anterior.FonteDadosId,
            Versao = await mapeamentos.UltimaVersaoAsync(anterior.FonteDadosId, ct) + 1,
            Formato = formato,
            ConfigJson = config.ParaJson(),
            Estado = estado,
            CriadoPor = actor.Nome
        };
        await mapeamentos.AddAsync(novo, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CriarMapeamento, EntidadesAuditoria.MapeamentoFonte, novo.Id,
            $"Antes: mapeamento v{anterior.Versao} de {fonte.Codigo} ({anterior.Estado.GetDescription().ToLowerInvariant()}), que não muda. " +
            $"Depois: v{novo.Versao} ({novo.Formato.GetDescription()}, {novo.Estado.GetDescription().ToLowerInvariant()}). Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(novo, fonte);
    }

    // --------------------------------------------------------------- locais ----

    public async Task<IReadOnlyList<LocalObservacaoResponse>> ListLocaisAsync(EstadoLocalObservacao? estado, CancellationToken ct) =>
        (await locais.ListAsync(ct)).Where(l => estado is null || l.Estado == estado).Select(ToResponse).ToList();

    public async Task<LocalObservacaoResponse> ConfirmarLocalAsync(Guid id, ConfirmarLocalRequest r, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "confirmar uma estação");
        var motivo = Motivo(r.Motivo);
        var local = await locais.GetByIdAsync(id, ct) ?? throw new NotFoundException("Local de observação não encontrado.");
        if ((r.Latitude is null) != (r.Longitude is null))
            throw new ValidacaoException("COORDENADAS_INCOMPLETAS", "latitude", "Indique latitude e longitude juntas.");
        if (r.Latitude is { } la && r.Longitude is { } lo && !CatalogoProvincias.DentroDeAngola(la, lo))
            throw new ValidacaoException("LOCAL_FORA_DE_ANGOLA", "latitude", "As coordenadas estão fora de Angola.");
        if (r.Provincia is { } pr && !Enum.IsDefined(pr))
            throw new ValidacaoException("PROVINCIA_INVALIDA", "provincia", "Província desconhecida.");

        var antes = Resumo(local);
        local.Latitude = r.Latitude ?? local.Latitude;
        local.Longitude = r.Longitude ?? local.Longitude;
        if (r.Provincia is { } p) { local.Provincia = p; local.Regiao = CatalogoProvincias.RegiaoClimatica(p); }
        local.Estado = EstadoLocalObservacao.Validado;
        await auditoria.RegistarAsync(AccoesAuditoria.ConfirmarLocalObservacao, EntidadesAuditoria.LocalObservacao, local.Id,
            $"Antes: {antes}. Depois: {Resumo(local)}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(local);
    }

    // --------------------------------------------------------------- núcleo ----

    /// <summary>
    /// Lê o original com o mapeamento, valida (regras do onboarding, esquema do contrato e ingestão em seco) e devolve o relatório
    /// e as observações no contrato. Não escreve nada. Com <paramref name="ajuste"/>, lê com a configuração ajustada a este
    /// ficheiro (derivada do mapeamento, registada no relatório de quem a pediu); a versão do conjunto continua a ser a do mapeamento.
    /// </summary>
    private async Task<(RelatorioValidacaoLote Relatorio, IReadOnlyList<ObservacaoContrato> Contrato, IReadOnlyDictionary<string, Provincia> Provincias)>
        ProcessarAsync(LoteImportacao lote, FonteDados fonte, MapeamentoFonte mapeamento, AjusteLote? ajuste, CancellationToken ct)
    {
        var bruto = await BrutoAsync(lote, ct);
        var existentes = await LocaisPorCodigoAsync(ct);
        var config = ConfigMapeamento.Ler(mapeamento.ConfigJson, mapeamento.Formato);
        if (ajuste is not null)
        {
            var errosAjuste = ajuste.Config.Validar(mapeamento.Formato);
            if (errosAjuste.Count > 0) throw new ValidacaoException("MAPEAMENTO_INVALIDO", "O ajuste do mapeamento a este ficheiro tem erros.", errosAjuste);
            config = ajuste.Config with { VersaoConjunto = config.VersaoConjunto };
        }
        var versaoConjunto = mapeamento.Formato == FormatoMapeamento.Canonico ? "(do ficheiro)" : $"{config.VersaoConjunto}-m{mapeamento.Versao}";

        ResultadoMapeamento r;
        var oc = new ColectorOcorrencias(opcoes.MaxExemplos);
        var documentos = new List<DocumentoObservacao>();
        if (mapeamento.Formato == FormatoMapeamento.Canonico)
        {
            var leitura = await adaptadores.Criar(opcoesObs.AdaptadorImportacao)
                .LerAsync(new PedidoLeitura(null, LeitorTabela.Texto(bruto, "utf-8")), ct);
            foreach (var (campo, msgs) in leitura.Erros)
                oc.Erro(msgs[0].Split(':')[0], "Erro de leitura do ficheiro canónico.", $"{campo}: {msgs[0]}");
            documentos.AddRange(leitura.Documentos);
            r = new ResultadoMapeamento([], [], leitura.Documentos.Count, new Dictionary<string, LocalMapeado>(), oc);
        }
        else
        {
            try { r = AplicacaoMapeamento.Aplicar(bruto, mapeamento.Formato, config, existentes, opcoes.MaxExemplos); }
            catch (ValidacaoException e)
            {
                foreach (var (campo, msgs) in e.Erros) oc.Erro(e.Codigo, e.Message, $"{campo}: {string.Join(" ", msgs)}");
                r = new ResultadoMapeamento([], [], 0, new Dictionary<string, LocalMapeado>(), oc);
            }
            oc = r.Ocorrencias;
            documentos.AddRange(r.Observacoes.AsParallel().AsOrdered()
                .Select(o => Documento(o, fonte, versaoConjunto, config.Qualidade, lote.HashSha256, config.Unidade)));
        }

        // Esquema do contrato observacao_v1, documento a documento.
        var contrato = contratos.Obter(ContratoObservacaoV1.NomeContrato);
        var convertidas = new List<ObservacaoContrato>();
        // F4: a conversão é pura (documento a documento), em paralelo e pela ordem original; os erros juntam-se depois, em série.
        var resultados = documentos.Count < 2000
            ? documentos.Select(contrato.Converter).ToList()
            : documentos.AsParallel().AsOrdered().Select(contrato.Converter).ToList();
        foreach (var (obs, errosDoc) in resultados)
        {
            foreach (var (campo, msgs) in errosDoc)
                foreach (var m in msgs) oc.Erro(m.Split(':')[0], "Não cumpre o contrato observacao_v1.", $"{campo}: {m}");
            if (obs is not null) convertidas.Add(obs);
        }
        foreach (var outra in convertidas.Where(o => !o.Fonte.Equals(fonte.Codigo, StringComparison.OrdinalIgnoreCase)))
            oc.Erro("FONTE_DIFERENTE", $"Observação de outra fonte num lote de {fonte.Codigo}.", $"{outra.Origem}: {outra.Fonte}");

        if (mapeamento.Formato == FormatoMapeamento.Canonico)
            r = r with
            {
                Observacoes = convertidas.Select(o => new ObservacaoMapeada(o.Local.Codigo,
                    new LocalMapeado(o.Local.Codigo, o.Local.Tipo, o.Local.Latitude, o.Local.Longitude, o.Local.Altitude, null),
                    o.DataInicio, o.DataFim, o.Granularidade, o.Milimetros, o.Origem)).ToList(),
                Locais = convertidas.Select(o => o.Local).DistinctBy(l => l.Codigo)
                    .ToDictionary(l => l.Codigo, l => new LocalMapeado(l.Codigo, l.Tipo, l.Latitude, l.Longitude, l.Altitude, null))
            };
        var completude = ValidacaoLote.Verificar(r, existentes, opcoes, opcoesObs);

        // Províncias: a declarada no mapeamento ou, sem ela, a da capital mais próxima (para a atribuição em sombra).
        var provincias = r.Locais.Values.DistinctBy(l => l.Codigo, StringComparer.OrdinalIgnoreCase).ToDictionary(l => l.Codigo,
            l => l.Provincia ?? existentes.GetValueOrDefault(l.Codigo)?.Provincia
                 ?? CatalogoProvincias.Todas.MinBy(p => DistanciaCalculator.Km(l.Latitude, l.Longitude, p.Latitude, p.Longitude))!.Provincia,
            StringComparer.OrdinalIgnoreCase);

        // Regras da ingestão (granularidade da fonte, locais, conflitos com o que já está gravado), em seco.
        IngestaoObservacoesResponse? seco = null;
        if (convertidas.Count == 0)
            oc.Erro("SEM_OBSERVACOES", "O mapeamento não produziu nenhuma observação.", $"{r.LinhasLidas} linhas lidas");
        else if (!oc.TemErros)
        {
            try { seco = await ingestao.IngerirAsync(convertidas, lote.HashSha256, ct, new OpcoesIngestao(lote.Id, Seco: true, ProvinciaPorLocal: provincias) { ConflitosEmQuarentena = true }); }
            catch (ValidacaoException e)
            {
                foreach (var (campo, msgs) in e.Erros)
                    foreach (var m in msgs) oc.Erro(m.Split(':')[0], "Regra da ingestão (contrato observacao_v1).", $"{campo}: {m}");
            }
        }

        var itens = oc.Itens;
        var obsLista = r.Observacoes;
        var erros = itens.Where(i => i.Severidade == Severidade.Erro).Sum(i => i.Contagem);
        var avisos = itens.Where(i => i.Severidade == Severidade.Aviso).Sum(i => i.Contagem);
        var resumo = $"{r.LinhasLidas} linhas → {obsLista.Count} observações ({obsLista.Count(o => o.Milimetros is not null)} com valor, " +
                     $"{obsLista.Count(o => o.Milimetros is null)} em falta) em {r.Locais.Count} locais. {erros} erro(s), {avisos} aviso(s)." +
                     (seco is not null ? $" Em seco: {seco.Gravadas} a gravar, {seco.JaExistentes} já existentes, {seco.LocaisCriados} locais novos." : "") +
                     (erros == 0 ? " Pode ser aceite." : " Corrija o mapeamento ou o ficheiro antes de aceitar.");
        var relatorio = new RelatorioValidacaoLote(mapeamento.Id, mapeamento.Versao, mapeamento.Formato, versaoConjunto,
            r.LinhasLidas, obsLista.Count, obsLista.Count(o => o.Milimetros is not null), obsLista.Count(o => o.Milimetros is null),
            r.Locais.Values.Select(l => l.Codigo).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            obsLista.Count > 0 ? obsLista.Min(o => o.Inicio) : null, obsLista.Count > 0 ? obsLista.Max(o => o.Fim) : null,
            completude, itens, erros, avisos, erros == 0, seco?.Gravadas, seco?.JaExistentes, seco?.LocaisCriados, resumo);
        return (relatorio, convertidas, provincias);
    }

    private static DocumentoObservacao Documento(ObservacaoMapeada o, FonteDados fonte, string versao, QualidadeObservacao qualidade, string hash,
        UnidadeValor unidade) =>
        new(new JsonObject
        {
            ["fonte"] = fonte.Codigo,
            ["versaoConjunto"] = versao,
            ["local"] = new JsonObject
            {
                ["tipo"] = o.Local.Tipo.ToString(),
                ["codigo"] = o.Local.Codigo,
                ["latitude"] = o.Local.Latitude,
                ["longitude"] = o.Local.Longitude,
                ["altitude"] = o.Local.Altitude is { } a ? JsonValue.Create(a) : null
            },
            ["inicio"] = ContratoObservacaoV1.Formatar(o.Inicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)),
            ["fim"] = ContratoObservacaoV1.Formatar(o.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)),
            ["granularidade"] = o.Granularidade.ToString(),
            ["milimetros"] = o.Milimetros is { } mm ? JsonValue.Create(mm) : null,
            ["qualidade"] = (o.Milimetros is null ? QualidadeObservacao.EmFalta : qualidade).ToString(),
            ["hashBruto"] = hash,
            // Origem do valor (fecho dos dados, D4): texto bruto, unidade, código de falta e linha.
            ["valorBruto"] = o.ValorBruto is { } vb && vb.Length <= 40 ? vb : null,
            ["unidadeOriginal"] = UnidadeValorJsonConverter.Nomes[unidade],
            ["codigoFalta"] = o.Milimetros is null ? o.CodigoFalta ?? "" : null,
            ["linhaOrigem"] = o.Origem.Length <= 60 ? o.Origem : o.Origem[..60]
        }, o.Origem);

    private async Task<MapeamentoFonte> MapeamentoParaAsync(LoteImportacao lote, FonteDados fonte, Guid? mapeamentoId, CancellationToken ct)
    {
        MapeamentoFonte? m;
        if (mapeamentoId is { } mid) m = await mapeamentos.GetByIdAsync(mid, ct) ?? throw new NotFoundException("Mapeamento não encontrado.");
        else
        {
            var lista = await mapeamentos.ListByFonteAsync(fonte.Id, ct);
            m = lista.LastOrDefault() ?? throw new ValidacaoException("MAPEAMENTO_EM_FALTA", "mapeamentoId",
                "A fonte ainda não tem mapeamento: inspeccione o lote primeiro (POST /api/v1/lotes/{id}/inspeccionar).");
        }
        if (m.FonteDadosId != lote.FonteDadosId)
            throw new ValidacaoException("MAPEAMENTO_DE_OUTRA_FONTE", "mapeamentoId", "O mapeamento é de outra fonte.");
        return m;
    }

    private async Task<(LoteImportacao, FonteDados)> LoteAsync(Guid id, CancellationToken ct)
    {
        var lote = await lotes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Lote não encontrado.");
        var fonte = await fontes.GetByIdAsync(lote.FonteDadosId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        return (lote, fonte);
    }

    private async Task<byte[]> BrutoAsync(LoteImportacao lote, CancellationToken ct) =>
        (await ficheiros.GetByHashAsync(lote.HashSha256, ct))?.Conteudo
        ?? throw new NotFoundException($"O original do lote ({lote.ArmazenamentoRef}) não foi encontrado.");

    private async Task<IReadOnlyDictionary<string, LocalObservacao>> LocaisPorCodigoAsync(CancellationToken ct) =>
        (await locais.ListAsync(ct)).ToDictionary(l => l.Codigo, StringComparer.OrdinalIgnoreCase);

    private async Task<LoteResponse> RespostaAsync(LoteImportacao l, FonteDados f, bool novo, CancellationToken ct, bool comRelatorio = true)
    {
        var mapeamento = l.MapeamentoId is { } mid ? await mapeamentos.GetByIdAsync(mid, ct) : null;
        JsonElement? relatorio = comRelatorio && l.RelatorioJson is { } rj ? JsonDocument.Parse(rj).RootElement.Clone() : null;
        return new LoteResponse(l.Id, f.Id, f.Codigo, l.NomeFicheiro, l.HashSha256, l.TamanhoBytes, l.RecebidoEm, l.RecebidoPor,
            l.MapeamentoId, mapeamento?.Versao, l.Estado, l.ArmazenamentoRef, await observacoes.CountByLoteAsync(l.Id, ct), relatorio, novo);
    }

    private static MapeamentoResponse ToResponse(MapeamentoFonte m, FonteDados f) =>
        new(m.Id, m.FonteDadosId, f.Codigo, m.Versao, m.Formato, m.Estado, m.CriadoPor, m.CreatedAt, JsonDocument.Parse(m.ConfigJson).RootElement.Clone());

    private static LocalObservacaoResponse ToResponse(LocalObservacao l) =>
        new(l.Id, l.Codigo, l.Tipo, l.Latitude, l.Longitude, l.Altitude, l.Regiao, l.Provincia, l.Estado);

    private static string Resumo(LocalObservacao l) =>
        $"{l.Codigo} em ({l.Latitude}, {l.Longitude}), província {l.Provincia?.GetDescription() ?? "por indicar"}, {l.Estado.GetDescription().ToLowerInvariant()}";

    private static string Normalizar(string json) => JsonNode.Parse(json)?.ToJsonString() ?? json;

    private static string Motivo(string? texto)
    {
        var m = texto?.Trim();
        if (string.IsNullOrWhiteSpace(m))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo (fica na auditoria).");
        return m.Length > 500 ? throw new ValidacaoException("MOTIVO_LONGO_DEMAIS", "motivo", "No máximo 500 caracteres.") : m;
    }
}
