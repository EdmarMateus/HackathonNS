using CadeLabs.Application.Onboarding;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Fonte das estações entregues pela NOSSA e o mapeamento predefinido nossa_estacao_csv_v1 (dados, não código).
/// Idempotente: só cria o que falta; nunca altera um mapeamento existente (uma correcção cria a versão seguinte).
/// O preset só se aplica a um ficheiro depois de a inspecção o confirmar (ver PresetFicheiro).
/// </summary>
public static class PacotesSeed
{
    public const string FonteNossa = "NOSSA_ESTACOES";
    public const string Preset = "nossa_estacao_csv_v1";

    /// <summary>
    /// Formato longo, uma linha por dia, metadados da estação repetidos em cada linha, vírgula final (coluna vazia, ignorada).
    /// [A CONFIRMAR] com a NOSSA: unidade (mm), hora de início do dia de observação, códigos de falta (hoje só a célula vazia).
    /// </summary>
    public static ConfigMapeamento ConfigPreset => new()
    {
        Codificacao = "utf-8",
        Separador = ",",
        Decimal = ".",
        Layout = LayoutTabela.Longo,
        Colunas = new ColunasMapeamento
        {
            Estacao = "Station Name", Data = "Date", Valor = "Precipitation", Latitude = "Lat.", Longitude = "Lon.", Altitude = "Alt."
        },
        FormatoData = "yyyy-MM-dd",
        FusoHorario = "Africa/Luanda",
        HoraInicioDia = 0,
        DataDoValor = DataDoValor.InicioDoDia,
        Unidade = UnidadeValor.Mm,
        CodigosEmFalta = [""],
        Granularidade = Granularidade.Diaria,
        Acumulacao = RegraAcumulacao.Nenhuma,
        VersaoConjunto = Preset,
        Qualidade = QualidadeObservacao.Preliminar
    };

    public static async Task SeedAsync(AppDbContext context, CancellationToken ct)
    {
        var fonte = await context.FontesDados.FirstOrDefaultAsync(f => f.Codigo == FonteNossa, ct);
        if (fonte is null)
        {
            fonte = new FonteDados
            {
                Codigo = FonteNossa, Nome = "Estações entregues pela NOSSA", Tipo = TipoFonteDados.Estacao, Papel = PapelFonte.Sombra,
                Estado = EstadoFonte.Quarentena, Activa = false, ResolucaoTemporal = Granularidade.Diaria, TipoAdapter = "ImportadorFicheiro",
                Licenca = "Entregue pela NOSSA para o hackathon; termos de uso [A CONFIRMAR].", CustoNota = "Sem custo.",
                Justificacao = "Séries diárias de estações (algumas \"Virtual Station\"), uma pasta por província. Em quarentena até cada " +
                               "ficheiro ser validado; depois em sombra até passar o gate de homologação."
            };
            context.FontesDados.Add(fonte);
            await context.SaveChangesAsync(ct);
        }
        if (await context.MapeamentosFonte.AnyAsync(m => m.FonteDadosId == fonte.Id, ct)) return;
        context.MapeamentosFonte.Add(new MapeamentoFonte
        {
            FonteDadosId = fonte.Id, Versao = 1, Formato = FormatoMapeamento.Csv, ConfigJson = ConfigPreset.ParaJson(),
            Estado = EstadoMapeamento.Rascunho, CriadoPor = $"seed (preset {Preset})"
        });
        await context.SaveChangesAsync(ct);
    }
}
