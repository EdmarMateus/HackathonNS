using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Fontes de chuva, locais de observação e atribuições por província. Idempotente: só insere o que falta (por código).
/// Papéis (Anexo A): o INAMET é a única Principal (índice e pagamento); o GGPN confirma o evento e o terreno; o CHIRPS compara o histórico
/// e substitui o INAMET quando falha (contingência).
/// </summary>
public static class FontesObservacoesSeed
{
    public const string Inamet = "INAMET";
    public const string Chirps = "CHIRPS";
    public const string Era5Land = "ERA5LAND";
    public const string Imerg = "IMERG";
    public const string Tamsat = "TAMSAT";
    public const string Simulada = "SIMULADA";
    // Fecho dos dados (D1): modelo de fontes recomendado pela NOSSA. Acrescentadas sem mexer nas fontes já configuradas.
    public const string Ggpen = "GGPEN";
    public const string Era5 = "ERA5";
    public const string Copernicus = "COPERNICUS";
    public const string Ecmwf = "ECMWF";
    public const string NasaPower = "NASA_POWER";
    public const string ChirpsPentadas = "CHIRPS_PENTADAS";

    private const string JustificacaoChirps = "Comparação histórica (consistência da perda esperada, A.2; diferença de 10 pontos, A.6) e substituto do INAMET " +
                                              "quando este falha (A.7). Provisória: falta medir o erro contra estações por região.";

    public static IReadOnlyList<FonteDados> Fontes =>
    [
        new()
        {
            Codigo = Inamet, Nome = "Estações INAMET", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Principal,
            Estado = EstadoFonte.Provisoria, Activa = false, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Dados do INAMET mediante acordo (a formalizar).", CustoNota = "A negociar com o INAMET.",
            Justificacao = "Fonte oficial e medida no terreno: é a principal declarada. Inactiva até haver séries recebidas; " +
                           "o erro dos dados (viés, erro absoluto médio, RMSE, correlação) mede-se quando houver série."
        },
        new()
        {
            Codigo = Chirps, Nome = "CHIRPS v3", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Contingencia,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Dados abertos do Climate Hazards Center (UCSB); confirmar os termos de citação.", CustoNota = "Sem custo de licença.",
            Justificacao = JustificacaoChirps
        },
        new()
        {
            Codigo = Era5Land, Nome = "ERA5-Land", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Copernicus (C3S); citar a fonte.", CustoNota = "Sem custo de licença.",
            Justificacao = "Reanálise (chuva modelada, não medida): confirma a principal e substitui-a quando falta (contingência)."
        },
        new()
        {
            Codigo = Imerg, Nome = "GPM IMERG V07", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "NASA, dados abertos.", CustoNota = "Sem custo de licença.",
            Justificacao = "Opcional: segunda opinião por satélite. Em sombra até haver comparação medida."
        },
        new()
        {
            Codigo = Tamsat, Nome = "TAMSAT v3.1", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Universidade de Reading, dados abertos.", CustoNota = "Sem custo de licença.",
            Justificacao = "Opcional: calibrada para África. Em sombra até haver comparação medida."
        },
        new()
        {
            Codigo = Simulada, Nome = "Fonte simulada (demonstração)", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria,
            Licenca = null, CustoNota = null, TipoAdapter = "FonteSimulada",
            Justificacao = "Cenários de demonstração. Nunca decide pagamentos e não tem atribuições."
        },
        new()
        {
            Codigo = Ggpen, Nome = "GGPEN — estimativa de precipitação por satélite", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Dados do GGPEN mediante acordo (a formalizar).", CustoNota = "A negociar com o GGPEN.",
            Justificacao = "Prioridade Crítica para a NOSSA: observação da Terra e dados geoespaciais. Com o INAMET forma o modelo nacional " +
                           "combinado: a estação decide e a estimativa por satélite confirma; sem ela o evento fica Preliminar."
        },
        new()
        {
            Codigo = Era5, Nome = "Copernicus ERA5 (via Open-Meteo)", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Contingencia,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "Era5OpenMeteo",
            Licenca = "Contém informação modificada do Copernicus Climate Change Service (ERA5). Dados servidos pela Open-Meteo " +
                      "(CC BY 4.0); o uso gratuito da API é só não comercial — o uso comercial pede plano pago (a confirmar com a NOSSA).",
            CustoNota = "Gratuito para uso não comercial; plano pago para uso comercial.",
            Justificacao = "Confirmação internacional e contingência quando o INAMET e o GGPEN estão incompletos: decide no máximo " +
                           "Preliminar (vai sempre à revisão do Operador). Atraso de cerca de 5 dias."
        },
        new()
        {
            Codigo = Copernicus, Nome = "Copernicus C3S (CDS)", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "Copernicus Climate Change Service (C3S), CC BY 4.0.", CustoNota = "Dados abertos mediante registo CDS.",
            Justificacao = "Fonte Copernicus para confirmação independente de seca ou excesso de chuva por grelha/reanálise."
        },
        new()
        {
            Codigo = Ecmwf, Nome = "ECMWF (IFS / Reanálise)", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Confirmacao,
            Estado = EstadoFonte.Provisoria, Activa = true, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "ECMWF Open Data / CC BY 4.0.", CustoNota = "Conforme termos ECMWF Open Data.",
            Justificacao = "Previsão e reanálise ECMWF para confirmação cruzada de eventos extremos (ausência ou excesso de chuva)."
        },
        new()
        {
            Codigo = NasaPower, Nome = "NASA POWER (opcional)", Tipo = TipoFonteDados.Reanalise, Papel = PapelFonte.Sombra,
            Estado = EstadoFonte.Sombra, Activa = false, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
            Licenca = "NASA, dados abertos.", CustoNota = "Sem custo de licença.",
            Justificacao = "Extra, não recomendada pela NOSSA. Em sombra e desactivada: sem adaptador próprio (só por ficheiro)."
        },
        new()
        {
            Codigo = ChirpsPentadas, Nome = "CHIRPS v3.0 (pêntadas, extraídas offline)", Tipo = TipoFonteDados.Grelha, Papel = PapelFonte.Sombra,
            Estado = EstadoFonte.Sombra, Activa = true, ResolucaoTemporal = Granularidade.Pentada, TipoAdapter = "ImportadorFicheiro",
            Licenca = "CC BY 4.0. Citar https://doi.org/10.15780/G2JQ0P e Funk et al. (2026).", CustoNota = "Sem custo de licença.",
            Justificacao = "Papel recomendado pela NOSSA para o CHIRPS: sombra (só para comparar). Recebe o CSV de " +
                           "tools/extrair_chuva.py por POST /fontes/chirps/importar; serve para lacunas, comparação e calibração."
        }
    ];

    /// <summary>Por cada província: (fonte, papel, prioridade). A ordem define quem serve primeiro.</summary>
    public static readonly (string Fonte, PapelFonte Papel, int Prioridade)[] AtribuicoesPorProvincia =
    [
        (Inamet, PapelFonte.Principal, 1),
        (Chirps, PapelFonte.Contingencia, 0),
        (Era5Land, PapelFonte.Confirmacao, 1),
        (Imerg, PapelFonte.Confirmacao, 2),
        (Tamsat, PapelFonte.Confirmacao, 3),
        (Era5Land, PapelFonte.Contingencia, 1),
        // Fecho dos dados (D1): o GGPEN confirma primeiro; o ERA5 da Open-Meteo é a contingência a seguir ao ERA5-Land.
        (Ggpen, PapelFonte.Confirmacao, 0),
        (Copernicus, PapelFonte.Confirmacao, 4),
        (Ecmwf, PapelFonte.Confirmacao, 5),
        (Era5, PapelFonte.Contingencia, 2)
    ];

    /// <summary>Estações de exemplo (nome INAMET da cidade; os códigos oficiais chegam com a lista do INAMET).</summary>
    private static readonly (string Codigo, double Lat, double Lon, Provincia Provincia)[] Estacoes =
    [
        ("INAMET-LUBANGO", -14.9177, 13.4925, Provincia.Huila),
        ("INAMET-HUAMBO", -12.7761, 15.7392, Provincia.Huambo),
        ("INAMET-BENGUELA", -12.5763, 13.4055, Provincia.Benguela),
        ("INAMET-SUMBE", -11.2061, 13.8437, Provincia.CuanzaSul),
        ("INAMET-MALANJE", -9.5402, 16.3410, Provincia.Malanje)
    ];

    /// <summary>Região R1–R7 do catálogo de províncias ([A CONFIRMAR] com o INAMET).</summary>
    public static RegiaoClimatica Regiao(Provincia p) => CatalogoProvincias.RegiaoClimatica(p);

    /// <summary>
    /// Bases anteriores tinham o CHIRPS como Principal. Só o INAMET o é (A.1): passa a comparação/contingência, com registo na auditoria.
    /// </summary>
    private static async Task CorrigirPapelDoChirpsAsync(AppDbContext context, CancellationToken ct)
    {
        var chirps = await context.FontesDados.FirstAsync(f => f.Codigo == Chirps, ct);
        var atribuicoes = await context.AtribuicoesFonte.Where(a => a.FonteDadosId == chirps.Id).ToListAsync(ct);
        var principais = atribuicoes.Where(a => a.Papel == PapelFonte.Principal).ToList();
        if (chirps.Papel != PapelFonte.Principal && principais.Count == 0) return;
        if (chirps.Papel == PapelFonte.Principal) (chirps.Papel, chirps.Justificacao) = (PapelFonte.Contingencia, JustificacaoChirps);
        foreach (var a in principais)
            if (atribuicoes.Any(o => o.Provincia == a.Provincia && o.Papel == PapelFonte.Contingencia)) context.AtribuicoesFonte.Remove(a);
            else (a.Papel, a.Prioridade) = (PapelFonte.Contingencia, 0);
        context.RegistosAuditoria.Add(new RegistoAuditoria
        {
            Actor = Application.Services.AuditoriaService.NomeSistema, Accao = Application.Auditoria.AccoesAuditoria.AlterarPapelAtribuicao, Entidade = "FonteDados", EntidadeId = chirps.Id,
            Detalhe = $"Papel do CHIRPS: Principal → Contingencia em {principais.Count} províncias. Anexo A: só o INAMET decide o índice e o pagamento."
        });
        await context.SaveChangesAsync(ct);
    }

    public static async Task SeedAsync(AppDbContext context, double resolucaoGrelhaGraus, CancellationToken ct)
    {
        var codigos = await context.FontesDados.Select(f => f.Codigo).ToListAsync(ct);
        foreach (var f in Fontes.Where(f => !codigos.Contains(f.Codigo)))
            context.FontesDados.Add(f);
        // Fontes gravadas antes do TipoAdapter: completa só o que está vazio (nunca sobrepõe uma configuração feita depois).
        var semAdapter = await context.FontesDados.Where(f => f.TipoAdapter == "").ToListAsync(ct);
        foreach (var f in semAdapter)
            f.TipoAdapter = Fontes.FirstOrDefault(x => x.Codigo == f.Codigo)?.TipoAdapter ?? "ImportadorFicheiro";
        await context.SaveChangesAsync(ct);

        await CorrigirPapelDoChirpsAsync(context, ct);

        var fontes = await context.FontesDados.ToDictionaryAsync(f => f.Codigo, f => f.Id, ct);
        var existentes = await context.AtribuicoesFonte.Select(a => new { a.Provincia, a.FonteDadosId, a.Papel }).ToListAsync(ct);
        foreach (var p in CatalogoProvincias.Todas)
        foreach (var (fonte, papel, prioridade) in AtribuicoesPorProvincia)
        {
            var fonteId = fontes[fonte];
            if (existentes.Any(e => e.Provincia == p.Provincia && e.FonteDadosId == fonteId && e.Papel == papel)) continue;
            context.AtribuicoesFonte.Add(new AtribuicaoFonte
            {
                Provincia = p.Provincia,
                RegiaoClimatica = Regiao(p.Provincia),
                FonteDadosId = fonteId,
                Papel = papel,
                Prioridade = prioridade,
                RegiaoValidada = false
            });
        }

        var locais = await context.LocaisObservacao.Select(l => l.Codigo).ToListAsync(ct);
        var regiaoPorCodigo = new Dictionary<string, RegiaoClimatica>();
        var provinciaPorCodigo = new Dictionary<string, Provincia>();
        foreach (var (codigo, lat, lon, provincia) in Estacoes)
        {
            regiaoPorCodigo[codigo] = Regiao(provincia);
            provinciaPorCodigo[codigo] = provincia;
            if (!locais.Contains(codigo))
                context.LocaisObservacao.Add(new LocalObservacao
                {
                    Tipo = TipoLocalObservacao.Estacao, Codigo = codigo, Latitude = lat, Longitude = lon,
                    Regiao = Regiao(provincia), Provincia = provincia, Estado = EstadoLocalObservacao.Validado
                });
        }
        // Uma célula da grelha no ponto de referência de cada capital de província.
        foreach (var p in CatalogoProvincias.Todas)
        {
            var (codigo, cLat, cLon) = FonteChuva.Celula(p.Latitude, p.Longitude, resolucaoGrelhaGraus);
            regiaoPorCodigo[codigo] = Regiao(p.Provincia);
            provinciaPorCodigo[codigo] = p.Provincia;
            if (locais.Contains(codigo)) continue;
            locais.Add(codigo);
            context.LocaisObservacao.Add(new LocalObservacao
            {
                Tipo = TipoLocalObservacao.Celula, Codigo = codigo, Latitude = cLat, Longitude = cLon,
                Regiao = Regiao(p.Provincia), Provincia = p.Provincia, Estado = EstadoLocalObservacao.Validado
            });
        }
        // Locais gravados antes da região ou da província: completa só os que estão em falta.
        foreach (var l in await context.LocaisObservacao.Where(l => l.Regiao == null || l.Provincia == null).ToListAsync(ct))
        {
            if (l.Regiao is null && regiaoPorCodigo.TryGetValue(l.Codigo, out var r)) l.Regiao = r;
            if (l.Provincia is null && provinciaPorCodigo.TryGetValue(l.Codigo, out var pr)) l.Provincia = pr;
        }

        await context.SaveChangesAsync(ct);
    }
}
