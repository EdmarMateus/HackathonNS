using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Onboarding;
using CadeLabs.Application.Onboarding.Pacotes;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Um ficheiro do pacote, como fica guardado em LotePacote.FicheirosJson.</summary>
public record FicheiroPacote(string Caminho, string Pasta, Provincia? Provincia, Guid LoteId, string HashSha256);

/// <summary>Linha do resumo do pacote: uma estação (um ficheiro).</summary>
public record ResumoFicheiroPacote(string Caminho, Provincia? Provincia, Guid LoteId, EstadoLote Estado, string? Estacao, string? Codigo,
    double? Latitude, double? Longitude, double? Altitude, DateOnly? Primeira, DateOnly? Ultima, decimal? CompletudePct,
    decimal? CompletudeNormalPct, int? AnosCompletosNormal, int? DiasZeroSuspeitos, string? Resolucao, IReadOnlyList<string> Alertas,
    IReadOnlyList<string> Erros, int? ObservacoesGravadas);

public record ResumoPacote(string Tipo, DateTime Em, int Ficheiros, int Validados, int ComErros, int Aceites,
    IReadOnlyList<ResumoFicheiroPacote> PorFicheiro, IReadOnlyList<SuspeitaDuplicado> PossiveisDuplicados, IReadOnlyList<string> Notas);

public class PacoteImportacaoService(
    IFonteDadosRepository fontes,
    IMapeamentoFonteRepository mapeamentos,
    ILotePacoteRepository pacotes,
    ILoteImportacaoRepository lotes,
    IFicheiroRecebidoRepository ficheiros,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IOnboardingFonteService onboarding,
    ITrabalhoService trabalhos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesPacotes opcoes,
    OpcoesOnboarding opcoesOnboarding,
    OpcoesObservacoes opcoesObs,
    OpcoesClimatologia normal,
    OpcoesUploads opcoesUploads,
    IUnitOfWork unitOfWork) : IPacoteImportacaoService
{
    private static readonly JsonSerializerOptions Json = ConfigMapeamento.Json;

    public async Task<PacoteResponse> ReceberAsync(string nome, IReadOnlyList<FicheiroRecebidoPacote> recebidos, Guid? fonteId, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "receber um pacote de dados");
        var fonte = fonteId is { } fid
            ? await fontes.GetByIdAsync(fid, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.")
            : await fontes.GetByCodigoAsync(opcoes.CodigoFonte, ct)
              ?? throw new ValidacaoException("FONTE_EM_FALTA", "fonteId", $"Não há a fonte \"{opcoes.CodigoFonte}\" (secção Pacotes:CodigoFonte): indique fonteId.");
        var mapeamento = (await mapeamentos.ListByFonteAsync(fonte.Id, ct)).LastOrDefault()
                         ?? throw new ValidacaoException("MAPEAMENTO_EM_FALTA", "fonteId", $"A fonte {fonte.Codigo} não tem mapeamento (preset).");

        var (entradas, ignorados) = await AbrirAsync(recebidos, ct);
        if (entradas.Count == 0)
            throw new ValidacaoException("PACOTE_VAZIO", "ficheiros", "O pacote não tem nenhum ficheiro CSV." +
                (ignorados.Count > 0 ? $" Ignorados: {string.Join(", ", ignorados.Take(10))}." : ""));

        var comHash = entradas.Select(e => (e.Pasta, e.Nome, e.Conteudo, Hash: Sha256(e.Conteudo))).OrderBy(e => $"{e.Pasta}/{e.Nome}", StringComparer.Ordinal).ToList();
        var hash = Sha256(Encoding.UTF8.GetBytes(string.Join("\n", comHash.Select(e => $"{e.Pasta}/{e.Nome}:{e.Hash}"))));
        var existente = await pacotes.GetByFonteEHashAsync(fonte.Id, hash, ct);
        if (existente is not null)
        {
            // Reimportar é idempotente: o mesmo pacote, os mesmos lotes; só volta a pedir a validação se ainda não houve nenhuma.
            if (existente.ResumoJson is null) await EnfileirarAsync(existente, TipoTrabalho.ValidarPacote, ct);
            return await RespostaAsync(existente, fonte, novo: false, ignorados, ct);
        }

        var lista = new List<FicheiroPacote>();
        foreach (var e in comHash)
        {
            var lote = await onboarding.ReceberAsync(fonte.Id, e.Nome, e.Conteudo, ct);
            lista.Add(new FicheiroPacote(string.IsNullOrEmpty(e.Pasta) ? e.Nome : $"{e.Pasta}/{e.Nome}", e.Pasta, CatalogoProvincias.Ler(e.Pasta), lote.Id, lote.HashSha256));
        }
        var pacote = new LotePacote
        {
            FonteDadosId = fonte.Id, MapeamentoId = mapeamento.Id, HashSha256 = hash, RecebidoEm = clock.AgoraUtc, RecebidoPor = actor.Nome,
            Nome = VerificacaoUpload.NomeSeguro(string.IsNullOrWhiteSpace(nome) ? "pacote" : nome, 200),
            Estado = EstadoPacote.Recebido, FicheirosJson = JsonSerializer.Serialize(lista, Json)
        };
        await pacotes.AddAsync(pacote, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberPacote, EntidadesAuditoria.LotePacote, pacote.Id,
            $"Antes: não existia. Depois: pacote \"{pacote.Nome}\" de {fonte.Codigo} com {lista.Count} ficheiros " +
            $"({string.Join(", ", lista.GroupBy(f => f.Provincia?.GetDescription() ?? $"pasta \"{f.Pasta}\" desconhecida").Select(g => $"{g.Key}: {g.Count()}"))}), " +
            $"mapeamento base v{mapeamento.Versao}, sha256 {hash}." + (ignorados.Count > 0 ? $" Ignorados: {string.Join(", ", ignorados)}." : ""), ct);
        await unitOfWork.SaveChangesAsync(ct);
        await EnfileirarAsync(pacote, TipoTrabalho.ValidarPacote, ct);
        return await RespostaAsync(pacote, fonte, novo: true, ignorados, ct);
    }

    public async Task<PacoteResponse> ResumoAsync(Guid id, CancellationToken ct)
    {
        var (pacote, fonte) = await PacoteAsync(id, ct);
        return await RespostaAsync(pacote, fonte, false, [], ct);
    }

    public async Task<PacoteResponse> AceitarAsync(Guid id, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "aceitar um pacote de dados");
        var (pacote, fonte) = await PacoteAsync(id, ct);
        if (pacote.Estado == EstadoPacote.Recebido)
            throw new ValidacaoException("PACOTE_NAO_VALIDADO", "estado", "O pacote ainda não foi validado: espere pelo trabalho de validação (GET /api/v1/pacotes/{id}/resumo).");
        await EnfileirarAsync(pacote, TipoTrabalho.AceitarPacote, ct);
        return await RespostaAsync(pacote, fonte, false, [], ct);
    }

    // ------------------------------------------------------------ trabalhos ----

    public async Task<object> ExecutarValidacaoAsync(Guid id, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var (pacote, fonte) = await PacoteAsync(id, ct);
        var preset = await PresetAsync(pacote, ct);
        var lista = Ficheiros(pacote);
        var linhas = new List<ResumoFicheiroPacote>();
        var series = new List<SerieParaComparar>();
        for (var i = 0; i < lista.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var f = lista[i];
            var (linha, serie) = await ValidarFicheiroAsync(pacote, fonte, preset, f, ct);
            linhas.Add(linha);
            if (serie?.Estacao is { } e) series.Add(new SerieParaComparar(f.Caminho, e.Nome, e.Latitude, e.Longitude, serie.Serie));
            await progresso.ReportarAsync((i + 1) * 100 / lista.Count, $"{i + 1} de {lista.Count} ficheiros validados ({f.Caminho}).", ct);
        }

        // 7) Possíveis duplicados entre as estações do pacote (só sinalizados; nunca fundidos).
        // TODO(P1f): comparar também com as estações já gravadas de pacotes anteriores (hoje só dentro do pacote).
        var duplicados = DuplicadosEstacoes.Procurar(series, opcoes);
        linhas = linhas.Select(l => duplicados.Any(d => d.A == l.Caminho || d.B == l.Caminho)
            ? l with { Alertas = l.Alertas.Append("POSSIVEL_DUPLICADO").ToList() } : l).ToList();

        var resumo = new ResumoPacote("validacao", clock.AgoraUtc, linhas.Count, linhas.Count(l => l.Estado is EstadoLote.Validado or EstadoLote.Aceite),
            linhas.Count(l => l.Erros.Count > 0), linhas.Count(l => l.Estado == EstadoLote.Aceite), linhas, duplicados, Notas(preset));
        var antes = pacote.Estado;
        if (pacote.Estado == EstadoPacote.Recebido) pacote.Estado = EstadoPacote.Validado;
        pacote.ResumoJson = JsonSerializer.Serialize(resumo, Json);
        await auditoria.RegistarSistemaAsync(AccoesAuditoria.ValidarPacote, EntidadesAuditoria.LotePacote, pacote.Id,
            $"Antes: {antes.GetDescription()}. Depois: {pacote.Estado.GetDescription()}. {resumo.Validados} de {resumo.Ficheiros} ficheiros validados, " +
            $"{resumo.ComErros} com erros (ficam em quarentena), {duplicados.Count} possíveis duplicados para revisão.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new { pacote = pacote.Id, resumo.Ficheiros, resumo.Validados, resumo.ComErros, duplicados = duplicados.Count };
    }

    public async Task<object> ExecutarAceitacaoAsync(Guid id, Guid trabalhoId, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var (pacote, fonte) = await PacoteAsync(id, ct);
        var preset = await PresetAsync(pacote, ct);
        var lista = Ficheiros(pacote);
        var anterior = pacote.ResumoJson is { } rj ? JsonSerializer.Deserialize<ResumoPacote>(rj, Json) : null;
        var linhas = new List<ResumoFicheiroPacote>();
        var aceites = 0;
        for (var i = 0; i < lista.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var f = lista[i];
            var linha = anterior?.PorFicheiro.FirstOrDefault(l => l.LoteId == f.LoteId) ?? Vazia(f, EstadoLote.EmQuarentena);
            var lote = await lotes.GetByIdAsync(f.LoteId, ct);
            try
            {
                if (lote is null) throw new NotFoundException("Lote não encontrado.");
                if (lote.Estado is not (EstadoLote.Validado or EstadoLote.Aceite))
                {
                    linhas.Add(linha with { Estado = lote.Estado });
                    continue; // só os validados; os outros não bloqueiam
                }
                var p = await PrepararAsync(fonte, preset, f, ct);
                if (p.Ajuste is null || p.Serie is null)
                    throw new ValidacaoException("FICHEIRO_MUDOU_DE_VALIDACAO", "ficheiro", "A preparação já não confirma o ficheiro: valide o pacote de novo.");
                var r = await onboarding.AceitarAsync(f.LoteId, pacote.MapeamentoId, ct, p.Ajuste);
                var marcadas = await observacoes.MarcarZerosAsync(f.LoteId, p.Serie.DiasSuspeitos, QualidadeObservacao.Suspeito, ct);
                if (marcadas > 0)
                    await auditoria.RegistarSistemaAsync(AccoesAuditoria.MarcarZerosSuspeitos, EntidadesAuditoria.LoteImportacao, f.LoteId,
                        $"Antes: {marcadas} zeros com qualidade {QualidadeObservacao.Preliminar.GetDescription()}. Depois: {QualidadeObservacao.Suspeito.GetDescription()} " +
                        $"(sequências de {opcoes.DiasZerosSeguidosSuspeitos}+ dias com 0 nos meses {string.Join(",", opcoes.MesesChuvosos)}). Valores não alterados.", ct);
                await unitOfWork.SaveChangesAsync(ct);
                aceites++;
                linhas.Add(linha with { Estado = EstadoLote.Aceite, ObservacoesGravadas = r.Lote.ObservacoesGravadas });
            }
            catch (Exception e) when (e is ValidacaoException or NotFoundException)
            {
                var codigo = e is ValidacaoException v ? v.Codigo : "NAO_ENCONTRADO";
                linhas.Add(linha with { Erros = linha.Erros.Append($"{codigo}: {e.Message}").ToList() });
            }
            await progresso.ReportarAsync((i + 1) * 100 / lista.Count, $"{i + 1} de {lista.Count} ficheiros ({f.Caminho}).", ct);
        }

        if (aceites > 0)
            await trabalhos.EnfileirarAsync(TipoTrabalho.RecalcularPentadas, new EntradaRecalculo(fonte.Id, null), $"pentadas:pacote:{pacote.Id}:{trabalhoId}", ct);
        var resumo = new ResumoPacote("aceitacao", clock.AgoraUtc, linhas.Count, linhas.Count(l => l.Estado is EstadoLote.Validado or EstadoLote.Aceite),
            linhas.Count(l => l.Erros.Count > 0), linhas.Count(l => l.Estado == EstadoLote.Aceite), linhas, anterior?.PossiveisDuplicados ?? [], Notas(preset));
        var antes = pacote.Estado;
        pacote.Estado = EstadoPacote.Aceite;
        pacote.ResumoJson = JsonSerializer.Serialize(resumo, Json);
        await auditoria.RegistarSistemaAsync(AccoesAuditoria.AceitarPacote, EntidadesAuditoria.LotePacote, pacote.Id,
            $"Antes: {antes.GetDescription()}. Depois: {pacote.Estado.GetDescription()}. {resumo.Aceites} de {resumo.Ficheiros} ficheiros aceites " +
            $"({aceites} nesta execução); os não validados ficaram em quarentena. Pêntadas recalculadas por trabalho.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new { pacote = pacote.Id, resumo.Ficheiros, resumo.Aceites, aceitesAgora = aceites, comErros = resumo.ComErros };
    }

    // --------------------------------------------------------------- núcleo ----

    private sealed record Preparacao(RelatorioInspeccao? Inspeccao, ConfirmacaoPreset? Preset, RelatorioSerieEstacao? Serie, string? Codigo,
        AjusteLote? Ajuste, IReadOnlyList<string> Erros);

    /// <summary>
    /// Inspecção (corre sempre), confirmação do preset, verificações da estação e a configuração ajustada ao ficheiro
    /// (estação com código, coordenadas e a província da pasta). Determinista: validar e aceitar dão o mesmo resultado.
    /// </summary>
    private async Task<Preparacao> PrepararAsync(FonteDados fonte, ConfigMapeamento preset, FicheiroPacote f, CancellationToken ct)
    {
        var bruto = (await ficheiros.GetByHashAsync(f.HashSha256, ct))?.Conteudo
                    ?? throw new NotFoundException($"O original de {f.Caminho} (sha256 {f.HashSha256}) não foi encontrado.");
        var existentes = (await locais.ListAsync(ct)).ToDictionary(l => l.Codigo, StringComparer.OrdinalIgnoreCase);
        var inspeccao = InspeccaoFicheiro.Inspeccionar(bruto, existentes, opcoesOnboarding, opcoesObs);
        var confirmacao = PresetFicheiro.Confirmar(preset, inspeccao, opcoesOnboarding.MaxExemplos);
        if (!confirmacao.Confirmado) return new Preparacao(inspeccao, confirmacao, null, null, null, []);

        var config = confirmacao.Config!;
        var tabela = LeitorTabela.Csv(LeitorTabela.Texto(bruto, config.Codificacao), config.Separador, config.LinhasSaltar);
        var serie = ValidacaoSerieEstacao.Verificar(tabela, config, f.Provincia, opcoes, normal, opcoesOnboarding.MaxExemplos);
        if (serie.TemErros || serie.Estacao is not { } e) return new Preparacao(inspeccao, confirmacao, serie, null, null, []);

        // Estação criada ou reconhecida por (nome normalizado, latitude, longitude): mesmo código com outras coordenadas não se reconhece sozinho.
        var codigo = NomeEstacao.Codigo(fonte.Codigo, e.NomeNormalizado);
        if (existentes.TryGetValue(codigo, out var ja)
            && (Math.Abs(ja.Latitude - e.Latitude) > opcoes.ToleranciaMesmaEstacaoGraus || Math.Abs(ja.Longitude - e.Longitude) > opcoes.ToleranciaMesmaEstacaoGraus))
            return new Preparacao(inspeccao, confirmacao, serie, codigo, null,
                [$"ESTACAO_COM_OUTRAS_COORDENADAS: {codigo} já existe em ({ja.Latitude}, {ja.Longitude}); o ficheiro diz ({e.Latitude}, {e.Longitude}). Reveja antes de aceitar."]);
        var ajuste = new AjusteLote(config with
        {
            Estacoes = new Dictionary<string, EstacaoMapeada>(StringComparer.OrdinalIgnoreCase)
            {
                [e.Nome] = new() { Codigo = codigo, Latitude = e.Latitude, Longitude = e.Longitude, Altitude = e.Altitude, Provincia = f.Provincia }
            }
        });
        return new Preparacao(inspeccao, confirmacao, serie, codigo, ajuste, []);
    }

    private async Task<(ResumoFicheiroPacote, RelatorioSerieEstacao?)> ValidarFicheiroAsync(LotePacote pacote, FonteDados fonte, ConfigMapeamento preset,
        FicheiroPacote f, CancellationToken ct)
    {
        Preparacao? p = null;
        RelatorioValidacaoLote? onb = null;
        var erros = new List<string>();
        try
        {
            p = await PrepararAsync(fonte, preset, f, ct);
            erros.AddRange(p.Erros);
            erros.AddRange((p.Preset?.Verificacoes ?? []).Concat(p.Serie?.Verificacoes ?? [])
                .Where(v => v.Severidade == Severidade.Erro).Select(v => $"{v.Codigo}: {v.Descricao} {string.Join(" | ", v.Exemplos)}"));
            if (p.Ajuste is not null)
            {
                onb = (await onboarding.ValidarAsync(f.LoteId, pacote.MapeamentoId, ct, p.Ajuste)).Relatorio;
                erros.AddRange(onb.Verificacoes.Where(v => v.Severidade == Severidade.Erro).Select(v => $"{v.Codigo}: {v.Descricao} ({v.Contagem}×)"));
            }
        }
        catch (Exception e) when (e is ValidacaoException or NotFoundException)
        {
            erros.Add($"{(e is ValidacaoException v ? v.Codigo : "NAO_ENCONTRADO")}: {e.Message}");
        }

        var lote = await lotes.GetByIdAsync(f.LoteId, ct);
        if (lote is not null)
        {
            if (erros.Count > 0 && lote.Estado == EstadoLote.Validado) lote.Estado = EstadoLote.EmQuarentena;
            lote.RelatorioJson = JsonSerializer.Serialize(new
            {
                tipo = "validacao_pacote",
                em = clock.AgoraUtc,
                pacote = pacote.Id,
                f.Caminho,
                provinciaDaPasta = f.Provincia,
                inspeccao = p?.Inspeccao is { } i
                    ? new { i.Formato, i.Codificacao, i.Separador, i.Cabecalho, i.FormatoData, i.DataAmbigua, i.UnidadeProvavel, i.RazaoUnidade, i.PorConfirmar }
                    : null,
                preset = p?.Preset?.Verificacoes,
                configEfectiva = p?.Ajuste?.Config,
                estacao = p?.Serie,
                codigoLocal = p?.Codigo,
                erros,
                relatorio = onb
            }, Json);
            await unitOfWork.SaveChangesAsync(ct);
        }

        var s = p?.Serie;
        var alertas = (p?.Preset?.Verificacoes ?? []).Concat(s?.Verificacoes ?? []).Concat(onb?.Verificacoes ?? [])
            .Where(v => v.Severidade == Severidade.Aviso).Select(v => $"{v.Codigo} ({v.Contagem})").Distinct().ToList();
        var linha = new ResumoFicheiroPacote(f.Caminho, f.Provincia, f.LoteId, lote?.Estado ?? EstadoLote.EmQuarentena, s?.Estacao?.Nome, p?.Codigo,
            s?.Estacao?.Latitude, s?.Estacao?.Longitude, s?.Estacao?.Altitude, s?.Primeira, s?.Ultima, s?.CompletudePct, s?.CompletudeNormalPct,
            s?.AnosCompletosNormal, s?.DiasZeroSuspeitos, s?.Resolucao.Descricao, alertas, erros, null);
        return (linha, erros.Count == 0 ? s : null);
    }

    private async Task<(IReadOnlyList<(string Pasta, string Nome, byte[] Conteudo)>, IReadOnlyList<string>)> AbrirAsync(
        IReadOnlyList<FicheiroRecebidoPacote> recebidos, CancellationToken ct)
    {
        var entradas = new List<(string, string, byte[])>();
        var ignorados = new List<string>();
        foreach (var r in recebidos)
        {
            var tipo = VerificacaoUpload.Detectar(r.Conteudo.AsSpan(0, Math.Min(r.Conteudo.Length, 4096)));
            if (tipo == TipoConteudo.Zip)
            {
                await VerificacaoUpload.PercorrerZipAsync(new MemoryStream(r.Conteudo), opcoesUploads, async (e, s) =>
                {
                    using var ms = new MemoryStream();
                    await s.CopyToAsync(ms, ct);
                    if (e.Tipo == TipoConteudo.Csv) entradas.Add((e.Pasta, e.Nome, ms.ToArray()));
                    else ignorados.Add($"{e.Pasta}/{e.Nome} ({VerificacaoUpload.Nome(e.Tipo)})");
                }, ct);
                continue;
            }
            var caminho = r.Caminho.Replace('\\', '/');
            var pasta = Path.GetDirectoryName(caminho)?.Replace('\\', '/').Split('/').LastOrDefault() ?? "";
            var nome = VerificacaoUpload.NomeSeguro(Path.GetFileName(caminho), opcoesUploads.MaxComprimentoNome);
            if (tipo == TipoConteudo.Csv) entradas.Add((pasta, nome, r.Conteudo));
            else ignorados.Add($"{caminho} ({VerificacaoUpload.Nome(tipo)})");
        }
        return (entradas, ignorados);
    }

    private async Task<ConfigMapeamento> PresetAsync(LotePacote pacote, CancellationToken ct)
    {
        var m = await mapeamentos.GetByIdAsync(pacote.MapeamentoId, ct) ?? throw new NotFoundException("Mapeamento base do pacote não encontrado.");
        var cfg = ConfigMapeamento.Ler(m.ConfigJson, m.Formato);
        // Fecho dos dados (D4): códigos de falta por configuração (Pacotes:CodigosEmFaltaAdicionais), somados aos do mapeamento.
        // Um -999 ou NA fica em falta (com o código guardado), nunca valor nem zero. [A CONFIRMAR] com a NOSSA.
        return cfg with { CodigosEmFalta = cfg.CodigosEmFalta.Concat(opcoes.CodigosEmFaltaAdicionais).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() };
    }

    private static List<string> Notas(ConfigMapeamento preset) =>
    [
        $"Mapeamento base \"{preset.VersaoConjunto}\": unidade {UnidadeValorJsonConverter.Nomes[preset.Unidade]}, fuso {preset.FusoHorario}, " +
        $"início do dia às {preset.HoraInicioDia}h e códigos de falta [{string.Join(", ", preset.CodigosEmFalta.Select(c => $"\"{c}\""))}] por confirmar com quem entrega.",
        "A província vem do nome da pasta, nunca do conteúdo. Estações novas ficam por validar.",
        "Os possíveis duplicados só são sinalizados: nenhuma estação é fundida sem decisão registada."
    ];

    private static ResumoFicheiroPacote Vazia(FicheiroPacote f, EstadoLote estado) =>
        new(f.Caminho, f.Provincia, f.LoteId, estado, null, null, null, null, null, null, null, null, null, null, null, null, [], [], null);

    private async Task EnfileirarAsync(LotePacote pacote, TipoTrabalho tipo, CancellationToken ct)
    {
        var chave = tipo == TipoTrabalho.ValidarPacote ? $"pacote-validar:{pacote.Id}" : $"pacote-aceitar:{pacote.Id}:{clock.AgoraUtc:yyyyMMddHHmmss}";
        var (t, _) = await trabalhos.EnfileirarAsync(tipo, new EntradaPacote(pacote.Id), chave, ct);
        pacote.TrabalhoId = t.Id;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<(LotePacote, FonteDados)> PacoteAsync(Guid id, CancellationToken ct)
    {
        var p = await pacotes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Pacote não encontrado.");
        var f = await fontes.GetByIdAsync(p.FonteDadosId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        return (p, f);
    }

    private static List<FicheiroPacote> Ficheiros(LotePacote p) => JsonSerializer.Deserialize<List<FicheiroPacote>>(p.FicheirosJson, Json) ?? [];

    private async Task<PacoteResponse> RespostaAsync(LotePacote p, FonteDados f, bool novo, IReadOnlyList<string> ignorados, CancellationToken ct)
    {
        var trabalho = p.TrabalhoId is { } tid ? await trabalhos.GetAsync(tid, ct) : null;
        JsonElement? resumo = p.ResumoJson is { } rj ? JsonDocument.Parse(rj).RootElement.Clone() : null;
        return new PacoteResponse(p.Id, f.Id, f.Codigo, p.MapeamentoId, p.Nome, p.HashSha256, p.RecebidoEm, p.RecebidoPor, p.Estado,
            Ficheiros(p).Select(x => new FicheiroPacoteResponse(x.Caminho, x.Pasta, x.Provincia, x.LoteId, x.HashSha256)).ToList(),
            ignorados, trabalho, resumo, novo);
    }

    private static string Sha256(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
}
