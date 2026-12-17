using System.Security.Cryptography;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Onboarding;
using CadeLabs.Application.Onboarding.Pacotes;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IImportacaoFicheiroService
{
    /// <summary>Recebe um ficheiro do formulário e devolve a prévia (lote Validado; nada gravado nas observações).</summary>
    Task<PreviaFicheiroDadosResponse> PreviaAsync(FicheiroDadosRequest request, string nomeFicheiro, byte[] conteudo, CancellationToken ct);

    /// <summary>
    /// Depois do POST /lotes/{id}/aceitar: se o lote veio do formulário, completa o local (município, origem das coordenadas),
    /// enfileira o pipeline (qualidade → pêntadas → climatologia) e devolve a cobertura da província. Outros lotes: sem mudanças.
    /// </summary>
    Task<AceitacaoLoteResponse> AposAceitarAsync(AceitacaoLoteResponse aceitacao, EstadoCobertura? antes, CancellationToken ct);

    /// <summary>Estado da cobertura da província de um lote do formulário (antes de aceitar); nulo para os outros lotes.</summary>
    Task<EstadoCobertura?> CoberturaDoLoteAsync(Guid loteId, CancellationToken ct);
}

/// <summary>
/// Importação de um ficheiro de cada vez (formulário do painel, F2 e F3). Reutiliza a maquinaria de lotes (receber, validar,
/// aceitar, rejeitar, reverter), o preset nossa_estacao_csv_v1 e o pipeline único do D2 (qualidade, quarentena e recálculos).
/// O local é (província, município normalizado); se o ficheiro trouxer a coluna da estação, é ela que manda.
/// </summary>
public class ImportacaoFicheiroService(
    IOnboardingFonteService onboarding,
    IFonteDadosRepository fontes,
    IMapeamentoFonteRepository mapeamentos,
    ILocalObservacaoRepository locais,
    ILoteImportacaoRepository lotes,
    IDadosQualidadeRepository dadosQualidade,
    IParametroActuarialRepository parametros,
    IConsultasCobertura consultas,
    ICoberturaService cobertura,
    IGeoService geo,
    IArmazenamentoFicheiros armazenamento,
    ITrabalhoService trabalhos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    OpcoesImportacao opcoes,
    OpcoesPacotes opcoesPacotes,
    OpcoesOnboarding opcoesOnboarding,
    OpcoesObservacoes opcoesObs,
    OpcoesClimatologia normal,
    OpcoesQualidade opcoesQualidade) : IImportacaoFicheiroService
{
    public const string ProvinciaInvalida = "PROVINCIA_INVALIDA";
    public const string MunicipioObrigatorio = "MUNICIPIO_OBRIGATORIO";
    public const string FicheiroUnico = "FICHEIRO_UNICO";
    public const string FicheiroDemasiadoGrande = "FICHEIRO_DEMASIADO_GRANDE";
    public const string FormatoNaoReconhecido = "FORMATO_NAO_RECONHECIDO";
    public const string CoordenadaForaDaProvincia = "COORDENADA_FORA_DA_PROVINCIA";
    public const string PreviaExpirada = "PREVIA_EXPIRADA";
    public const string JaImportadoNoutroLocal = "FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL";
    public const int MaxMunicipio = 120;

    /// <summary>Campos que o formulário reconhece sem mapeamento (cabeçalho dos ficheiros da NOSSA).</summary>
    public static readonly IReadOnlyList<string> CamposEsperados =
        ["Date (data, obrigatória)", "Precipitation (mm, obrigatória)", "Station Name (opcional)", "Lat. e Lon. (opcionais, com Station Name)", "Alt. (opcional)"];

    public static string NormalizarMunicipio(string municipio) => NomeEstacao.Normalizar(municipio);

    public async Task<PreviaFicheiroDadosResponse> PreviaAsync(FicheiroDadosRequest r, string nomeFicheiro, byte[] conteudo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "importar um ficheiro de dados");
        // 1) Formulário.
        if (r.FonteId is not { } fonteId)
            throw new ValidacaoException("CAMPO_OBRIGATORIO", "fonteId", "Escolha a fonte de dados (lista em GET /api/v1/fontes).");
        var provincia = CatalogoProvincias.Ler(r.Provincia)
                        ?? throw new ValidacaoException(ProvinciaInvalida, "provincia", "Escolha uma das 21 províncias (lista em GET /api/v1/provincias).");
        var municipio = string.Join(' ', (r.Municipio ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (municipio.Length == 0 || NormalizarMunicipio(municipio).Length == 0)
            throw new ValidacaoException(MunicipioObrigatorio, "municipio", "Indique o município (ou outra região dentro da província).");
        if (municipio.Length > MaxMunicipio)
            throw new ValidacaoException(MunicipioObrigatorio, "municipio", $"O município tem no máximo {MaxMunicipio} caracteres.");
        if (r.Latitude.HasValue != r.Longitude.HasValue)
            throw new ValidacaoException("COORDENADAS_INCOMPLETAS", "latitude", "Indique a latitude e a longitude, ou nenhuma das duas.");
        if (r.Latitude is { } la0 && r.Longitude is { } lo0 && !CatalogoProvincias.DentroDeAngola(la0, lo0))
            throw new ValidacaoException("COORDENADAS_FORA_DE_ANGOLA", "latitude", "As coordenadas estão fora de Angola (ou latitude e longitude trocadas).");
        var licenca = UsoPermitido.Restrito;
        if (!string.IsNullOrWhiteSpace(r.Licenca) && (!Enum.TryParse(r.Licenca.Trim(), true, out licenca) || !Enum.IsDefined(licenca)))
            throw new ValidacaoException("LICENCA_INVALIDA", "licenca", "A licença é Restrito (por omissão) ou Livre.");

        // 2) Limites: um ficheiro de cada vez, processado na hora.
        var linhas = ContarLinhasDeDados(conteudo);
        if (conteudo.LongLength > opcoes.MaxBytes || linhas > opcoes.MaxLinhas)
            throw Grande(conteudo.LongLength, linhas);
        if (LinhaComFormula(conteudo) is { } linhaFormula)
            throw new ValidacaoException("FICHEIRO_COM_FORMULAS", "ficheiro",
                $"O ficheiro tem fórmulas de folha de cálculo (linha {linhaFormula}). Exporte os valores como CSV simples.");
        var fonte = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");

        // 3) Formato: mapeamento indicado, ou o preset da NOSSA (com ou sem a coluna da estação).
        var existentes = (await locais.ListAsync(ct)).ToDictionary(l => l.Codigo, StringComparer.OrdinalIgnoreCase);
        var inspeccao = InspeccaoFicheiro.Inspeccionar(conteudo, existentes, opcoesOnboarding, opcoesObs);
        var (mapeamentoBase, config, formato, avisosFormato) = await FormatoAsync(fonte, r.MapeamentoId, inspeccao, ct);
        var temEstacao = !string.IsNullOrWhiteSpace(config.Colunas.Estacao);

        // 4) Local: coluna da estação (manda) ou (província, município normalizado).
        var avisos = new List<string>(avisosFormato);
        var erros = new List<string>();
        var normalizado = NormalizarMunicipio(municipio);
        string codigo, nomeLocal;
        double lat, lon;
        double? alt = null;
        var origem = r.Latitude.HasValue ? OrigemCoordenadas.Informada : OrigemCoordenadas.CentroideProvincia;
        LocalObservacao? existente;
        RelatorioSerieEstacao? serieEstacao = null;
        if (temEstacao)
        {
            var tabela = LeitorTabela.Csv(LeitorTabela.Texto(conteudo, config.Codificacao), config.Separador, config.LinhasSaltar);
            serieEstacao = ValidacaoSerieEstacao.Verificar(tabela, config, provincia, opcoesPacotes, normal, opcoesOnboarding.MaxExemplos);
            avisos.AddRange(serieEstacao.Verificacoes.Where(v => v.Severidade == Severidade.Aviso).Select(Texto));
            erros.AddRange(serieEstacao.Verificacoes.Where(v => v.Severidade == Severidade.Erro).Select(Texto));
            if (serieEstacao.Estacao is not { } e)
                throw new ConteudoNaoReconhecidoException(FormatoNaoReconhecido, "O ficheiro não tem uma só estação com coordenadas legíveis.",
                    new Dictionary<string, string[]> { ["ficheiro"] = [.. erros.DefaultIfEmpty("Estação ilegível.")] });
            codigo = NomeEstacao.Codigo(fonte.Codigo, e.NomeNormalizado);
            nomeLocal = e.Nome;
            (lat, lon, alt) = (e.Latitude, e.Longitude, e.Altitude);
            origem = OrigemCoordenadas.Informada;
            existente = existentes.GetValueOrDefault(codigo);
            if (r.Latitude.HasValue)
                avisos.Add("COORDENADAS_DO_FICHEIRO: o ficheiro traz as coordenadas da estação; as do formulário foram ignoradas.");
        }
        else
        {
            var codigoFormulario = NomeEstacao.Codigo(fonte.Codigo, $"{NomeEstacao.Normalizar(provincia.ToString())}_{normalizado}");
            existente = existentes.Values.FirstOrDefault(l => l.Provincia == provincia && l.MunicipioNormalizado == normalizado
                                                             && l.Estado != EstadoLocalObservacao.Fundida)
                        ?? existentes.GetValueOrDefault(codigoFormulario);
            codigo = existente?.Codigo ?? NomeEstacao.Codigo(fonte.Codigo, $"{NomeEstacao.Normalizar(provincia.ToString())}_{normalizado}");
            nomeLocal = existente?.Codigo ?? $"{municipio} ({provincia.GetDescription()})";
            if (r.Latitude is { } la && r.Longitude is { } lo) (lat, lon) = (la, lo);
            else if (existente is not null)
            {
                (lat, lon, alt) = (existente.Latitude, existente.Longitude, existente.Altitude);
                origem = existente.OrigemCoordenadas ?? OrigemCoordenadas.Informada;
            }
            else
            {
                (lat, lon) = await CentroideAsync(provincia, ct);
                avisos.Add("COORDENADAS_APROXIMADAS: sem coordenadas, o local fica no centroide da província até alguém indicar onde está a estação.");
            }
        }
        var aviso = await ForaDaProvinciaAsync(provincia, lat, lon, ct);
        if (aviso is not null && origem != OrigemCoordenadas.CentroideProvincia) avisos.Add(aviso);

        var ajuste = new AjusteLote(config with
        {
            CodigosEmFalta = config.CodigosEmFalta.Concat(opcoesPacotes.CodigosEmFaltaAdicionais).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            Estacoes = new Dictionary<string, EstacaoMapeada>(StringComparer.OrdinalIgnoreCase)
            {
                [temEstacao ? nomeLocal : ChaveLocal] = new()
                {
                    Codigo = codigo, Latitude = lat, Longitude = lon, Altitude = alt, Provincia = provincia, Tipo = TipoLocalObservacao.Estacao
                }
            }
        });

        // 5) Lote: o mesmo ficheiro para a mesma fonte é o mesmo lote (idempotente).
        var recebido = await onboarding.ReceberAsync(fonte.Id, nomeFicheiro, conteudo, ct);
        var lote = await lotes.GetByIdAsync(recebido.Id, ct) ?? throw new NotFoundException("Lote não encontrado.");
        var jaImportado = lote.Estado == EstadoLote.Aceite;
        if (jaImportado && lote.CodigoLocal is { } outro && !outro.Equals(codigo, StringComparison.OrdinalIgnoreCase))
            throw new ConflitoException(JaImportadoNoutroLocal, $"Este ficheiro já foi importado para outro local ({outro}). Um ficheiro pertence a um só local.");
        if (jaImportado && lote.CodigoLocal is null)
            avisos.Add("FICHEIRO_JA_IMPORTADO: este ficheiro já tinha sido aceite por outro caminho; aceitar não tem efeito.");
        if (lote.Estado == EstadoLote.Rejeitado)
            throw new ConflitoException("LOTE_REJEITADO", "Este ficheiro foi rejeitado antes. Corrija-o e envie-o de novo (o conteúdo tem de mudar).");

        // 6) Leitura em seco: contagens da prévia.
        var mapeado = AplicacaoMapeamento.Aplicar(conteudo, mapeamentoBase.Formato, ajuste.Config, existentes, opcoesOnboarding.MaxExemplos);
        var diarias = mapeado.Observacoes.Where(o => o.Granularidade == Granularidade.Diaria).ToList();
        var resumo = await ResumoAsync(fonte.Id, existente, diarias, linhas, ct);
        var periodo = diarias.Count == 0 ? null
            : new PeriodoPreviaResponse(diarias.Min(o => o.Inicio), diarias.Max(o => o.Inicio), diarias.Max(o => o.Inicio).DayNumber - diarias.Min(o => o.Inicio).DayNumber + 1);
        if (diarias.Count == 0) erros.Add("SEM_OBSERVACOES: nenhuma linha com data e valor legíveis.");

        // 7) Validação pela maquinaria de lotes (estado Validado ou EmQuarentena), guardando o ajuste para o aceitar.
        bool podeAceitar;
        if (!jaImportado)
        {
            if (erros.Count == 0)
            {
                var v = await onboarding.ValidarAsync(lote.Id, mapeamentoBase.Id, ct, ajuste);
                erros.AddRange(v.Relatorio.Verificacoes.Where(x => x.Severidade == Severidade.Erro).Select(Texto));
                avisos.AddRange(v.Relatorio.Verificacoes.Where(x => x.Severidade == Severidade.Aviso).Select(Texto)
                    .Where(a => !a.StartsWith("ESTACAO_NOVA_POR_VALIDAR") || existente is null));
            }
            lote = (await lotes.GetByIdAsync(lote.Id, ct))!;
        }
        podeAceitar = !jaImportado && lote.Estado == EstadoLote.Validado && erros.Count == 0;
        var agora = clock.AgoraUtc;
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            if (!jaImportado)
            {
                lote.Provincia = provincia;
                lote.Municipio = municipio;
                lote.CodigoLocal = codigo;
                lote.AjusteJson = ajuste.Config.ParaJson();
                lote.PreviaEm = agora;
            }
            await auditoria.RegistarAsync(AccoesAuditoria.PreverFicheiroDados, EntidadesAuditoria.LoteImportacao, lote.Id,
                $"Prévia de \"{lote.NomeFicheiro}\" ({linhas} linhas, sha256 {lote.HashSha256}) para {codigo} em {municipio}, {provincia.GetDescription()}: " +
                $"{resumo.Validas} válidas, {resumo.Suspeitas} suspeitas, {resumo.Rejeitadas} rejeitadas, {resumo.EmFalta} em falta, " +
                $"{resumo.DuplicadasIgnoradas} duplicadas, {resumo.ConflitosEmQuarentena} em conflito. Lote {lote.Estado.GetDescription()}" +
                $"{(jaImportado ? " (já importado)" : "")}. Licença {licenca}. Nada gravado nas observações.", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        if (licenca != UsoPermitido.Restrito) await armazenamento.AlterarUsoAsync(lote.HashSha256, licenca, ct);

        // 8) Cobertura: actual e estimada (estação suposta validada).
        var hipotetico = new LocalObservacao
        {
            Codigo = codigo, Tipo = TipoLocalObservacao.Estacao, Latitude = lat, Longitude = lon, Altitude = alt, Provincia = provincia,
            Regiao = CatalogoProvincias.RegiaoClimatica(provincia), Estado = EstadoLocalObservacao.Validado, Virtual = existente?.Virtual ?? false
        };
        var serie = await SerieEstimadaAsync(existente, diarias, resumo, ct);
        var (estadoActual, estadoEstimado, motivos) = await cobertura.EstimarComEstacaoAsync(provincia, hipotetico, serie, ct);
        var explicacao = estadoEstimado > estadoActual
            ? $"Depois de aceitar{(existente?.Estado == EstadoLocalObservacao.Validado ? "" : " e de validar a estação")}, {provincia.GetDescription()} passa de {estadoActual.GetDescription()} para {estadoEstimado.GetDescription()}."
            : $"A província fica {estadoActual.GetDescription()}." + (motivos.Count > 0 ? $" A estação ainda não conta: {string.Join(" ", motivos)}" : "");

        var estadoLocal = existente?.Estado ?? EstadoLocalObservacao.PorValidar;
        return new PreviaFicheiroDadosResponse(lote.Id, lote.Estado, jaImportado, podeAceitar, (lote.PreviaEm ?? agora).AddHours(opcoes.ExpiracaoPreviaHoras),
            formato, fonte.Id, fonte.Codigo,
            new FicheiroPreviaResponse(lote.NomeFicheiro, lote.HashSha256, linhas, conteudo.LongLength, licenca),
            periodo,
            new LocalPreviaResponse(existente?.Id, codigo, nomeLocal, provincia, municipio, lat, lon, existente is null,
                origem == OrigemCoordenadas.CentroideProvincia, origem, estadoLocal),
            resumo, avisos.Distinct().ToList(), erros.Distinct().ToList(),
            new CoberturaProvinciaResponse(provincia, provincia.GetDescription(), estadoActual, CoberturaCalculator.CorToken(estadoActual),
                estadoEstimado, CoberturaCalculator.CorToken(estadoEstimado), explicacao));
    }

    public async Task<EstadoCobertura?> CoberturaDoLoteAsync(Guid loteId, CancellationToken ct)
    {
        var lote = await lotes.GetByIdAsync(loteId, ct);
        return lote?.AjusteJson is null || lote.Provincia is not { } p ? null : (await cobertura.ZonaAsync(p.ToString(), ct)).Estado;
    }

    public async Task<AceitacaoLoteResponse> AposAceitarAsync(AceitacaoLoteResponse aceitacao, EstadoCobertura? antes, CancellationToken ct)
    {
        var lote = await lotes.GetByIdAsync(aceitacao.Lote.Id, ct);
        if (lote?.AjusteJson is null || lote.Provincia is not { } provincia || lote.CodigoLocal is null) return aceitacao;

        // GetByCodigoAsync não acompanha a entidade: relê-se pelo id para gravar as mudanças.
        var local = await locais.GetByCodigoAsync(lote.CodigoLocal, ct) is { } l ? await locais.GetByIdAsync(l.Id, ct) : null;
        if (local is not null)
        {
            await unitOfWork.ExecutarEmTransacaoAsync(async () =>
            {
                var mudou = false;
                if (local.Municipio is null && lote.Municipio is { } m)
                {
                    local.Municipio = m;
                    local.MunicipioNormalizado = NormalizarMunicipio(m);
                    mudou = true;
                }
                if (local.OrigemCoordenadas is null)
                {
                    local.OrigemCoordenadas = await CoincideComCentroideAsync(provincia, local, ct)
                        ? OrigemCoordenadas.CentroideProvincia : OrigemCoordenadas.Informada;
                    mudou = true;
                }
                // A estação nova só fica Validada se as coordenadas forem exactas e quem aceita for o Gestor (decisão auditada).
                if (local.Estado == EstadoLocalObservacao.PorValidar && local.OrigemCoordenadas == OrigemCoordenadas.Informada
                    && actor.Perfil == PerfilActor.Gestor)
                {
                    local.Estado = EstadoLocalObservacao.Validado;
                    local.MotivoEstado = $"Validada pelo Gestor na importação do ficheiro {lote.NomeFicheiro} (coordenadas indicadas).";
                    await auditoria.RegistarAsync(AccoesAuditoria.ValidarEstacaoFicheiro, EntidadesAuditoria.LoteImportacao, lote.Id,
                        $"Antes: {local.Codigo} por validar. Depois: validada (Gestor, coordenadas indicadas, {lote.Municipio}, {provincia.GetDescription()}).", ct);
                    mudou = true;
                }
                if (mudou) await unitOfWork.SaveChangesAsync(ct);
            }, ct);
        }

        // Pipeline do D2: qualidade → pêntadas → climatologia (cada passo pede o seguinte). A chave torna-o idempotente.
        var (trabalho, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.AvaliarQualidade,
            new EntradaRecalculo(lote.FonteDadosId, null), $"qualidade:{lote.FonteDadosId}:{lote.HashSha256}", ct);
        var zona = await cobertura.ZonaAsync(provincia.ToString(), ct);
        var estadoAntes = antes ?? zona.Estado;
        var explicacao = local?.Estado == EstadoLocalObservacao.Validado
            ? $"{provincia.GetDescription()}: {zona.EstadoDescricao}."
            : $"{provincia.GetDescription()}: {zona.EstadoDescricao}. A estação {lote.CodigoLocal} está por validar: só conta para a cobertura depois de validada.";
        var jaImportado = aceitacao.JaImportado || (aceitacao.Ingestao.Gravadas == 0 && aceitacao.Ingestao.JaExistentes > 0);
        if (estadoAntes != zona.Estado)
            explicacao = $"{provincia.GetDescription()} passou de {estadoAntes.GetDescription()} para {zona.EstadoDescricao}.";
        return aceitacao with
        {
            TrabalhoId = trabalho.Id, JaImportado = jaImportado,
            CoberturaProvincia = new CoberturaProvinciaResponse(provincia, provincia.GetDescription(), estadoAntes,
                CoberturaCalculator.CorToken(estadoAntes), zona.Estado, zona.CorToken, explicacao)
        };
    }

    // ------------------------------------------------------------------------------------------------------------------------

    private const string ChaveLocal = "local";

    /// <summary>Número da primeira linha com uma célula que começa por =, @ ou por + e - seguidos de letra ou parêntese (fórmula); nulo se nenhuma.</summary>
    public static int? LinhaComFormula(byte[] conteudo)
    {
        var texto = System.Text.Encoding.UTF8.GetString(conteudo);
        var n = 0;
        foreach (var linha in texto.Split('\n'))
        {
            n++;
            foreach (var bruta in linha.Split(',', ';', '\t'))
            {
                var c = bruta.Trim().Trim('"').TrimStart();
                if (c.Length == 0) continue;
                if (c[0] is '=' or '@') return n;
                if (c[0] is '+' or '-' && c.Length > 1 && (char.IsLetter(c[1]) || c[1] == '(')) return n;
            }
        }
        return null;
    }

    private static int ContarLinhasDeDados(byte[] conteudo)
    {
        var n = 0;
        foreach (var b in conteudo) if (b == (byte)'\n') n++;
        if (conteudo.Length > 0 && conteudo[^1] != (byte)'\n') n++;
        return Math.Max(0, n - 1);
    }

    private PedidoDemasiadoGrandeException Grande(long bytes, int linhas) =>
        new(FicheiroDemasiadoGrande,
            $"O ficheiro passa o limite ({opcoes.MaxTamanhoMb} MB e {opcoes.MaxLinhas} linhas). Envie um ficheiro de cada vez: uma estação, uma província.",
            new Dictionary<string, string[]> { ["ficheiro"] = [$"{bytes} bytes, {linhas} linhas de dados."] });

    private static string Texto(ItemRelatorio v) =>
        $"{v.Codigo}: {v.Descricao}" + (v.Exemplos.Count > 0 ? $" ({string.Join("; ", v.Exemplos.Take(3))})" : "");

    /// <summary>Mapeamento e configuração: o indicado (da fonte), ou o preset da NOSSA confirmado pelo ficheiro (com ou sem a estação).</summary>
    private async Task<(MapeamentoFonte Base, ConfigMapeamento Config, string Formato, IReadOnlyList<string> Avisos)> FormatoAsync(
        FonteDados fonte, Guid? mapeamentoId, RelatorioInspeccao inspeccao, CancellationToken ct)
    {
        if (inspeccao.Formato != FormatoMapeamento.Csv)
            throw NaoReconhecido(inspeccao, $"O ficheiro não é um CSV (lido como {inspeccao.Formato}).");
        if (mapeamentoId is { } mid)
        {
            var m = await mapeamentos.GetByIdAsync(mid, ct) ?? throw new NotFoundException("Mapeamento não encontrado.");
            if (m.FonteDadosId != fonte.Id) throw new ValidacaoException("MAPEAMENTO_DE_OUTRA_FONTE", "mapeamentoId", "O mapeamento é de outra fonte.");
            return (m, ConfigMapeamento.Ler(m.ConfigJson, m.Formato), "mapeamento", []);
        }

        var fontePreset = await fontes.GetByCodigoAsync(opcoesPacotes.CodigoFonte, ct);
        var preset = fontePreset is null ? null : (await mapeamentos.ListByFonteAsync(fontePreset.Id, ct)).LastOrDefault();
        if (preset is null)
            throw NaoReconhecido(inspeccao, $"Não há mapeamento predefinido (fonte {opcoesPacotes.CodigoFonte}): escolha um mapeamento.");
        var cfg = ConfigMapeamento.Ler(preset.ConfigJson, preset.Formato);
        var completo = PresetFicheiro.Confirmar(cfg, inspeccao, opcoesOnboarding.MaxExemplos);
        var (confirmacao, formato) = (completo, "nossa_estacao_csv");
        if (!completo.Confirmado)
        {
            var reduzido = cfg with { Colunas = cfg.Colunas with { Estacao = null, Latitude = null, Longitude = null, Altitude = null } };
            (confirmacao, formato) = (PresetFicheiro.Confirmar(reduzido, inspeccao, opcoesOnboarding.MaxExemplos), "nossa_serie_csv");
        }
        if (!confirmacao.Confirmado || confirmacao.Config is null)
            throw NaoReconhecido(inspeccao, "As colunas do ficheiro não correspondem às dos ficheiros da NOSSA: escolha um mapeamento (mapeamentoId).");

        var avisos = confirmacao.Verificacoes.Where(v => v.Severidade == Severidade.Aviso).Select(Texto).ToList();
        var paraFonte = await MapeamentoDaFonteAsync(fonte, preset, ct);
        return (paraFonte, confirmacao.Config, formato, avisos);
    }

    /// <summary>O mapeamento da fonte com a configuração do preset: o próprio preset, um igual já copiado ou uma cópia nova (auditada).</summary>
    private async Task<MapeamentoFonte> MapeamentoDaFonteAsync(FonteDados fonte, MapeamentoFonte preset, CancellationToken ct)
    {
        if (preset.FonteDadosId == fonte.Id) return preset;
        var igual = (await mapeamentos.ListByFonteAsync(fonte.Id, ct)).LastOrDefault(m => m.Formato == preset.Formato && m.ConfigJson == preset.ConfigJson);
        if (igual is not null) return igual;
        var copia = new MapeamentoFonte
        {
            FonteDadosId = fonte.Id, Versao = await mapeamentos.UltimaVersaoAsync(fonte.Id, ct) + 1, Formato = preset.Formato,
            ConfigJson = preset.ConfigJson, Estado = preset.Estado, CriadoPor = actor.Nome
        };
        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            await mapeamentos.AddAsync(copia, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.PreverFicheiroDados, EntidadesAuditoria.LoteImportacao, null,
                $"Mapeamento v{copia.Versao} de {fonte.Codigo} criado a partir do predefinido ({opcoesPacotes.CodigoFonte} v{preset.Versao}).", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        return copia;
    }

    private static ConteudoNaoReconhecidoException NaoReconhecido(RelatorioInspeccao i, string mensagem) =>
        new(FormatoNaoReconhecido, mensagem, new Dictionary<string, string[]>
        {
            ["colunasEncontradas"] = [.. i.Cabecalho.Where(c => c.Length > 0)],
            ["camposEsperados"] = [.. CamposEsperados]
        });

    private async Task<(double Lat, double Lon)> CentroideAsync(Provincia p, CancellationToken ct)
    {
        var zona = (await consultas.ZonasAsync(ct)).FirstOrDefault(z => z.Provincia == p);
        if (zona is not null) return (zona.CentroideLatitude, zona.CentroideLongitude);
        var info = CatalogoProvincias.Todas.First(x => x.Provincia == p);
        return (info.Latitude, info.Longitude);
    }

    private async Task<bool> CoincideComCentroideAsync(Provincia p, LocalObservacao l, CancellationToken ct)
    {
        var (lat, lon) = await CentroideAsync(p, ct);
        return Math.Abs(l.Latitude - lat) < 1e-9 && Math.Abs(l.Longitude - lon) < 1e-9;
    }

    /// <summary>Com o polígono da província (geoBoundaries), confirma se o ponto cai dentro; sem polígono, a capital mais próxima.</summary>
    private async Task<string?> ForaDaProvinciaAsync(Provincia p, double lat, double lon, CancellationToken ct)
    {
        var zona = (await consultas.ZonasAsync(ct)).FirstOrDefault(z => z.Provincia == p);
        if (zona?.GeometriaGeoJson is { } g && geo.LerGeoJson(g).Features is { Count: > 0 } f)
            return geo.Contem(f[0], lat, lon) ? null
                : $"{CoordenadaForaDaProvincia}: ({lat:0.####}, {lon:0.####}) não cai dentro de {p.GetDescription()}. Confirme a província ou as coordenadas (não bloqueia).";
        var proxima = CatalogoProvincias.Todas.MinBy(x => DistanciaCalculator.Km(lat, lon, x.Latitude, x.Longitude))!;
        return proxima.Provincia == p ? null
            : $"{CoordenadaForaDaProvincia}: a capital mais próxima de ({lat:0.####}, {lon:0.####}) é {proxima.Nome}, não {p.GetDescription()}. Método aproximado (não bloqueia).";
    }

    private async Task<ResumoPreviaResponse> ResumoAsync(Guid fonteId, LocalObservacao? existente, IReadOnlyList<ObservacaoMapeada> diarias, int linhas,
        CancellationToken ct)
    {
        var porDia = new Dictionary<DateOnly, decimal?>();
        foreach (var o in diarias) porDia.TryAdd(o.Inicio, o.Milimetros);
        var gravadas = existente is null ? []
            : (await dadosQualidade.ObservacoesParaQualidadeLeituraAsync(fonteId, existente.Id, null, ct))
                .Where(o => o.Granularidade == Granularidade.Diaria).GroupBy(o => o.Inicio).ToDictionary(g => g.Key, g => g.First().Milimetros);
        int duplicadas = 0, conflitos = 0;
        foreach (var (dia, mm) in porDia)
        {
            if (!gravadas.TryGetValue(dia, out var g)) continue;
            if (g == mm) duplicadas++; else conflitos++;
        }

        var hoje = clock.Hoje;
        var p = await LeitorParametros.ObterAsync(parametros,
            [CodigosParametros.QualidadeMaxDiarioMm, CodigosParametros.QualidadeZerosSeguidosMax, CodigosParametros.QualidadeRepetidosMax], hoje, ct);
        var regiao = existente?.Regiao?.ToString();
        var regras = new RegrasQualidade(p[CodigosParametros.QualidadeMaxDiarioMm].Valor, (int)p[CodigosParametros.QualidadeZerosSeguidosMax].Valor,
            (int)p[CodigosParametros.QualidadeRepetidosMax].Valor, opcoesQualidade.MesesChuvosos(regiao), hoje);
        var avaliacoes = QualidadeDadosCalculator.Avaliar(porDia.Select(kv => new ObservacaoQualidade(Guid.NewGuid(), kv.Key, kv.Value)), regras);
        var emFalta = porDia.Count(kv => kv.Value is null);
        var comValor = porDia.Count - emFalta;
        var suspeitas = avaliacoes.Count(a => a.Estado == EstadoQualidadeObservacao.Suspeita);
        var rejeitadas = avaliacoes.Count(a => a.Estado == EstadoQualidadeObservacao.Rejeitada);
        var validas = Math.Max(0, comValor - suspeitas - rejeitadas);
        var lacunas = porDia.Count == 0 ? 0
            : porDia.Keys.Max().DayNumber - porDia.Keys.Min().DayNumber + 1 - comValor;
        return new ResumoPreviaResponse(linhas, validas, suspeitas, rejeitadas, emFalta, duplicadas, conflitos, lacunas);
    }

    /// <summary>Série que a estação terá depois de aceitar (a existente com os dias novos), para a estimativa da cobertura.</summary>
    private async Task<SerieEstacao> SerieEstimadaAsync(LocalObservacao? existente, IReadOnlyList<ObservacaoMapeada> diarias, ResumoPreviaResponse resumo,
        CancellationToken ct)
    {
        var comValor = diarias.Where(o => o.Milimetros is not null).Select(o => o.Inicio).Distinct().ToList();
        var primeira = diarias.Count > 0 ? diarias.Min(o => o.Inicio) : clock.Hoje;
        var ultima = diarias.Count > 0 ? diarias.Max(o => o.Inicio) : clock.Hoje;
        var actual = existente is null ? null : (await consultas.SeriesEstacoesAsync(ct)).FirstOrDefault(s => s.LocalId == existente.Id);
        if (actual is null)
            return new SerieEstacao(existente?.Id ?? Guid.Empty, primeira, ultima, comValor.Count, diarias.Count, resumo.Suspeitas);
        var novos = Math.Max(0, comValor.Count - resumo.DuplicadasIgnoradas - resumo.ConflitosEmQuarentena);
        return new SerieEstacao(actual.LocalId, primeira < actual.Primeira ? primeira : actual.Primeira, ultima > actual.Ultima ? ultima : actual.Ultima,
            actual.DiasComValor + novos, actual.Observacoes + novos, actual.Suspeitos + resumo.Suspeitas);
    }
}
