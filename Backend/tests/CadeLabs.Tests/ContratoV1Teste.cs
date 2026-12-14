using System.Globalization;
using System.Text;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Adapters;

namespace CadeLabs.Tests;

/// <summary>Ajuda a escrever CSV observacao_v1 nos testes e a montar o serviço de ingestão com os adaptadores reais.</summary>
public static class ContratoV1Teste
{
    public static readonly string Cabecalho = string.Join(",", ImportadorFicheiroAdapter.ColunasCsv);
    public static readonly string Hash = new('a', 64);

    private static readonly Dictionary<string, (double Lat, double Lon)> Coordenadas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INAMET-LUBANGO"] = (-14.9177, 13.4925),
        ["INAMET-HUAMBO"] = (-12.7761, 15.7392)
    };

    /// <summary>
    /// Uma linha CSV v1. <paramref name="fimIncluido"/> é o último dia (o contrato usa o dia seguinte, excluído).
    /// Granularidade e qualidade deduzem-se se não forem dadas (mm vazio ou NA → EmFalta, senão Preliminar).
    /// </summary>
    public static string Linha(string fonte, string local, string inicio, string fimIncluido, string mm, string versao,
        string? granularidade = null, string? qualidade = null, string tipo = "Estacao", double? lat = null, double? lon = null)
    {
        var (la, lo) = lat is not null && lon is not null ? (lat.Value, lon.Value)
            : Coordenadas.GetValueOrDefault(local, (-12.0, 16.0));
        var i = DateOnly.Parse(inicio, CultureInfo.InvariantCulture);
        var f = DateOnly.Parse(fimIncluido, CultureInfo.InvariantCulture);
        granularidade ??= PeriodoObservacao.Classificar(i, f)?.ToString() ?? nameof(Granularidade.Diaria);
        qualidade ??= mm is "" or "NA" ? "EmFalta" : "Preliminar";
        return string.Join(",", fonte, versao, tipo, local, la.ToString(CultureInfo.InvariantCulture), lo.ToString(CultureInfo.InvariantCulture), "",
            $"{i:yyyy-MM-dd}T00:00:00Z", $"{f.AddDays(1):yyyy-MM-dd}T00:00:00Z", granularidade, mm, qualidade, Hash);
    }

    public static byte[] Csv(params string[] linhas) => Encoding.UTF8.GetBytes(string.Join("\n", [Cabecalho, .. linhas]));

    public static AdapterFactory Adaptadores(OpcoesObservacoes? opcoes = null) =>
        new([new ImportadorFicheiroAdapter(opcoes ?? new OpcoesObservacoes()), new FonteSimuladaAdapter(new OpcoesFonteSimulada())]);

    public static RegistoContratos Contratos() => new([new ContratoObservacaoV1()]);

    public static ObservacaoService Servico(FontesObservacoesFalsos repo, AuditoriaFalsa auditoria, UnitOfWorkFalso uow,
        PerfilActor perfil = PerfilActor.FuncionarioNossa, OpcoesObservacoes? opcoes = null)
    {
        opcoes ??= new OpcoesObservacoes();
        return new ObservacaoService(repo, repo, repo, repo, repo, Adaptadores(opcoes), Contratos(), auditoria, new ActorFalso(perfil),
            new RelogioFixo(new DateOnly(2026, 12, 14)), opcoes, uow);
    }
}
