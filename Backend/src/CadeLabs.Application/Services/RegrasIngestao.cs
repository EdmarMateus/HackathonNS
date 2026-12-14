using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Regras de uma observação do contrato, comuns à ingestão normal (EF, tudo ou nada em memória) e à importação em massa
/// (streaming + COPY). Funções puras: as mesmas mensagens e códigos nos dois caminhos.
/// </summary>
public static class RegrasIngestao
{
    public delegate void Erro(string campo, string codigo, string mensagem);

    public static bool MesmoLocal(LocalObservacao existente, LocalContrato recebido, OpcoesObservacoes opcoes) =>
        existente.Tipo == recebido.Tipo
        && Math.Abs(existente.Latitude - recebido.Latitude) <= opcoes.ToleranciaCoordenadasGraus
        && Math.Abs(existente.Longitude - recebido.Longitude) <= opcoes.ToleranciaCoordenadasGraus;

    /// <summary>
    /// Local novo, Por validar. Região: a da província declarada pela fonte ou, sem ela, a da capital de província mais
    /// próxima ([A CONFIRMAR] com os polígonos do INAMET).
    /// </summary>
    public static LocalObservacao NovoLocal(LocalContrato l, Provincia? declarada)
    {
        var provincia = declarada ?? CatalogoProvincias.Todas.MinBy(p => DistanciaCalculator.Km(l.Latitude, l.Longitude, p.Latitude, p.Longitude))!.Provincia;
        return new LocalObservacao
        {
            Tipo = l.Tipo,
            Codigo = l.Codigo,
            Latitude = l.Latitude,
            Longitude = l.Longitude,
            Altitude = l.Altitude,
            Regiao = CatalogoProvincias.RegiaoClimatica(provincia),
            Provincia = declarada,
            Estado = EstadoLocalObservacao.PorValidar
        };
    }

    /// <summary>Local já gravado (ou já criado neste ficheiro) com as mesmas coordenadas, ou um novo se estiver em Angola.</summary>
    public static LocalObservacao? ResolverLocal(ObservacaoContrato o, LocalObservacao? existente, Provincia? declarada,
        OpcoesObservacoes opcoes, Erro erro, out bool novo)
    {
        novo = false;
        if (existente is null)
        {
            if (!CatalogoProvincias.DentroDeAngola(o.Local.Latitude, o.Local.Longitude))
            {
                erro("local", "LOCAL_FORA_DE_ANGOLA", $"As coordenadas de {o.Local.Codigo} estão fora de Angola.");
                return null;
            }
            novo = true;
            return NovoLocal(o.Local, declarada);
        }
        if (!MesmoLocal(existente, o.Local, opcoes))
        {
            erro("local", "LOCAL_DIFERENTE",
                $"O local {o.Local.Codigo} já existe como {existente.Tipo} em ({existente.Latitude}, {existente.Longitude}); " +
                $"chegou como {o.Local.Tipo} em ({o.Local.Latitude}, {o.Local.Longitude}). Um código é um só sítio.");
            return null;
        }
        return existente;
    }

    /// <summary>Período, granularidade e valor. Devolve a granularidade do período, ou nulo se houver erro.</summary>
    public static Granularidade? VerificarPeriodoEValor(ObservacaoContrato o, FonteDados? fonte, OpcoesObservacoes opcoes, Erro erro)
    {
        var ok = true;
        Granularidade? granularidade = null;
        if (o.InicioUtc.TimeOfDay != TimeSpan.Zero || o.FimUtc.TimeOfDay != TimeSpan.Zero)
        {
            erro("inicio", "PERIODO_NAO_ALINHADO",
                "Início e fim têm de ser às 00:00:00Z. Uma fonte cujo dia começa a outra hora indica a data do dia de observação (no mapeamento).");
            ok = false;
        }
        else
        {
            granularidade = o.FimUtc > o.InicioUtc ? PeriodoObservacao.Classificar(o.DataInicio, o.DataFim) : null;
            if (granularidade is null)
            {
                erro("fim", "PERIODO_INVALIDO",
                    "O período (fim excluído) tem de ser um dia, uma pêntada (1–5, 6–10, 11–15, 16–20, 21–25, 26–fim) ou uma década (1–10, 11–20, 21–fim).");
                ok = false;
            }
            else if (granularidade != o.Granularidade)
            {
                erro("granularidade", "GRANULARIDADE_INCOERENTE",
                    $"Declarada {o.Granularidade.GetDescription().ToLowerInvariant()}, mas o período é {granularidade.Value.GetDescription().ToLowerInvariant()}.");
                ok = false;
            }
            else if (fonte is not null && granularidade != fonte.ResolucaoTemporal)
            {
                erro("granularidade", "GRANULARIDADE_DIFERENTE_DA_FONTE",
                    $"A fonte {fonte.Codigo} publica valores com granularidade {fonte.ResolucaoTemporal.GetDescription().ToLowerInvariant()}; esta é {granularidade.Value.GetDescription().ToLowerInvariant()}.");
                ok = false;
            }
        }

        if (o.Milimetros is { } mm && granularidade is not null)
        {
            var limite = opcoes.LimiteMmPorDia * PeriodoObservacao.Dias(o.DataInicio, o.DataFim);
            if (mm > limite)
            { erro("milimetros", "MM_FORA_DO_PLAUSIVEL", $"{mm.ToMm()} passa o limite de plausibilidade ({limite.ToMm()} para o período)."); ok = false; }
        }
        if (o.Milimetros is { } mm2 && mm2.Scale > opcoes.MaxCasasDecimaisMm)
        { erro("milimetros", "MM_CASAS_DECIMAIS", $"No máximo {opcoes.MaxCasasDecimaisMm} casas decimais (o valor não é arredondado na entrada)."); ok = false; }
        return ok ? granularidade : null;
    }
}
