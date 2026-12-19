using System.Globalization;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class EstacaoService(
    IEstacaoMeteorologicaRepository repository,
    IObservacaoChuvaRepository observacaoRepository,
    IAuditoriaService auditoria,
    IActorContext actor,
    IUnitOfWork unitOfWork,
    IClock clock) : IEstacaoService
{
    public const int MaxDiasObservacoes = 366;
    public const int MaxLinhasImportacao = 5000;
    public static readonly string[] Colunas = ["codigo", "nome", "provincia", "latitude", "longitude", "fonte"];

    public async Task<IReadOnlyList<LeituraResponse>> ListObservacoesAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        _ = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Estação não encontrada.");
        var fim = ate ?? clock.Hoje;
        var inicio = de ?? fim.AddDays(-59);
        if (inicio > fim)
            throw new DomainException("A data 'de' tem de ser anterior ou igual a 'ate'.");
        if (fim.DayNumber - inicio.DayNumber + 1 > MaxDiasObservacoes)
            throw new DomainException($"Peça no máximo {MaxDiasObservacoes} dias de cada vez.");
        return (await observacaoRepository.ListAsync(id, inicio, fim, ct))
            .OrderBy(o => o.Data)
            .Select(o => new LeituraResponse(o.Data, o.Milimetros, o.Fonte))
            .ToList();
    }

    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct) => await ListAsync(null, null, ct);

    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(Provincia? provincia, string? tipo, CancellationToken ct)
    {
        TipoFonteChuva? t = tipo is null ? null : FonteChuvaMapper.Ler(tipo) ?? throw new DomainException("tipo inválido. Use ESTACAO ou CHIRPS_GRADE.");
        return (await repository.ListAsync(ct))
            .Where(e => provincia is null || e.Provincia == provincia)
            .Where(e => t is null || e.Tipo == t)
            .Select(ToResponse)
            .ToList();
    }

    /// <summary>
    /// Importa a lista real de estações (CSV com cabeçalho: codigo,nome,provincia,latitude,longitude,fonte; separador "," ou ";";
    /// decimais com ponto). Upsert pelo código. Linhas com erro são ignoradas e listadas; as boas são gravadas.
    /// </summary>
    public async Task<ImportacaoEstacoesResponse> ImportarCsvAsync(string csv, CancellationToken ct)
    {
        if (actor.Perfil is PerfilActor.Agricultor or PerfilActor.Inspector)
            throw new AccaoNaoPermitidaException("Só a NOSSA ou o INAMET podem importar estações.");
        if (string.IsNullOrWhiteSpace(csv))
            throw new DomainException("O ficheiro CSV está vazio.");

        var linhas = csv.Replace("\r\n", "\n").Split('\n');
        var sep = linhas[0].Contains(';') ? ';' : ',';
        var cabecalho = linhas[0].Trim().TrimStart('﻿').Split(sep).Select(c => c.Trim().ToLowerInvariant()).ToArray();
        var faltam = Colunas.Where(c => !cabecalho.Contains(c)).ToList();
        if (faltam.Count > 0)
            throw new DomainException($"Faltam colunas no cabeçalho: {string.Join(", ", faltam)}. Use o modelo docs/estacoes-template.csv.");
        if (linhas.Length - 1 > MaxLinhasImportacao)
            throw new DomainException($"No máximo {MaxLinhasImportacao} linhas de cada vez.");
        int Col(string nome) => Array.IndexOf(cabecalho, nome);

        var erros = new List<ErroImportacaoResponse>();
        int lidas = 0, criadas = 0, actualizadas = 0;
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nomes = (await repository.ListAsync(ct)).ToDictionary(e => e.Nome, e => e.Codigo, StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i < linhas.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(linhas[i]) || linhas[i].TrimStart().StartsWith('#')) continue;
            lidas++;
            var c = linhas[i].Split(sep).Select(x => x.Trim().Trim('"')).ToArray();
            if (c.Length < cabecalho.Length) { erros.Add(new(i + 1, $"Esperava {cabecalho.Length} colunas, tem {c.Length}.")); continue; }

            var codigo = c[Col("codigo")];
            var nome = c[Col("nome")];
            var provincia = CatalogoProvincias.Ler(c[Col("provincia")]);
            var latOk = double.TryParse(c[Col("latitude")], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat);
            var lonOk = double.TryParse(c[Col("longitude")], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon);
            // Texto → enum fechado OrigemDados (vazio = INAMET; "DEMO" = Simulada). Sem comparar nomes de fontes.
            var textoFonte = c[Col("fonte")];
            OrigemDados? fonte = textoFonte.Length == 0 ? OrigemDados.Inamet
                : textoFonte.Equals("DEMO", StringComparison.OrdinalIgnoreCase) ? OrigemDados.Simulada
                : !char.IsDigit(textoFonte[0]) && Enum.TryParse<OrigemDados>(textoFonte, true, out var origem) && Enum.IsDefined(origem) ? origem
                : null;

            string? motivo = codigo.Length is 0 or > 60 ? "Código vazio ou com mais de 60 caracteres."
                : nome.Length is 0 or > 150 ? "Nome vazio ou com mais de 150 caracteres."
                : codigo.StartsWith(Models.FonteChuva.PrefixoCelula, StringComparison.OrdinalIgnoreCase) ? "O prefixo CHIRPS: é reservado para células da grelha."
                : !vistos.Add(codigo) ? $"Código {codigo} repetido no ficheiro."
                : provincia is null ? $"Província desconhecida: \"{c[Col("provincia")]}\". Use uma das 21 (ex.: Huíla, Cuando, Moxico Leste)."
                : !latOk || !lonOk ? "Latitude/longitude inválidas (use ponto decimal: -14.9177)."
                : !CatalogoProvincias.DentroDeAngola(lat, lon) ? "Coordenadas fora de Angola."
                : fonte is null ? "Fonte desconhecida (use INAMET ou Simulada)."
                : nomes.TryGetValue(nome, out var codigoDoNome) && !string.Equals(codigoDoNome, codigo, StringComparison.OrdinalIgnoreCase)
                    ? $"Já existe outra estação com o nome \"{nome}\"."
                : null;
            if (motivo is not null) { erros.Add(new(i + 1, motivo)); continue; }

            var estacao = await repository.GetForUpdateByCodigoAsync(codigo, ct);
            if (estacao is null)
            {
                estacao = new EstacaoMeteorologica { Codigo = codigo };
                await repository.AddAsync(estacao, ct);
                criadas++;
            }
            else actualizadas++;
            estacao.Nome = nome;
            estacao.Provincia = provincia!.Value;
            estacao.Latitude = lat;
            estacao.Longitude = lon;
            estacao.Fonte = fonte!.Value;
            estacao.Tipo = TipoFonteChuva.Estacao;
            estacao.Demo = fonte == OrigemDados.Simulada;
            nomes[nome] = codigo;
        }

        await auditoria.RegistarAsync(AccoesAuditoria.ImportarEstacoes, EntidadesAuditoria.Estacao, null,
            $"Importação de estações: {lidas} linhas, {criadas} criadas, {actualizadas} actualizadas, {erros.Count} com erro.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new ImportacaoEstacoesResponse(lidas, criadas, actualizadas, erros,
            "As estações importadas passam a ser usadas nas novas cotações (a mais próxima dentro do raio do produto). " +
            "As apólices já emitidas mantêm a fonte que tinham.");
    }

    internal static EstacaoResponse ToResponse(EstacaoMeteorologica e)
    {
        var regiao = CatalogoProvincias.Regiao(e.Provincia);
        return new(e.Id, e.Nome, e.Provincia, e.Provincia.GetDescription(), e.Latitude, e.Longitude, e.Fonte,
            e.Codigo, FonteChuvaMapper.Codigo(e.Tipo), e.Demo, e.Demo || e.Fonte == OrigemDados.Simulada, regiao.Codigo, regiao.Nome, e.Virtual);
    }
}
