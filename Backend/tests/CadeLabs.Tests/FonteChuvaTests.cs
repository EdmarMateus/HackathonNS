using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class FonteChuvaTests
{
    [Fact]
    public async Task IngestaoPorGrelha_CriaCelula_EEIdempotentePorFonteEData()
    {
        var hoje = new DateOnly(2026, 12, 12);
        var estacoes = new EstacaoRepositorioFalso();
        var obs = new ObservacaoRepositorioFalso();
        var eventos = new IngestaoChuvaIdempotenteTests.EventosFalsos();
        var notif = new NotificacaoFalsa();
        var proc = new EventoProcessor(estacoes, obs, eventos, new ApoliceRepositorioFalso(), notif,
            new FonteChuvaService(estacoes, new OpcoesCobertura()), new CasoRegistoFalso(), new RelogioFixo(hoje), new UnitOfWorkFalso());

        var dia = hoje.AddDays(-1);
        var r1 = await proc.ProcessarChuvaAsync(new ChuvaInametRequest(null, dia, 7m, "CHIRPS_GRADE", "-15.5,20.0"), OrigemDados.Inamet, CancellationToken.None);
        var r2 = await proc.ProcessarChuvaAsync(new ChuvaInametRequest(null, dia, 9m, "CHIRPS_GRADE", "CHIRPS:-15.475:20.025"), OrigemDados.Inamet, CancellationToken.None);

        var celula = Assert.Single(estacoes.Estacoes);
        Assert.Equal(TipoFonteChuva.ChirpsGrade, celula.Tipo);
        Assert.Equal("CHIRPS:-15.475:20.025", celula.Codigo);
        Assert.Equal(Provincia.Cuando, celula.Provincia);
        Assert.Equal(celula.Id, r1.EstacaoId);
        Assert.Equal(celula.Id, r2.EstacaoId);
        var leitura = Assert.Single(obs.Observacoes);  // actualiza, não duplica
        Assert.Equal(9m, leitura.Milimetros);
        Assert.Single(eventos.Eventos);
        Assert.False(r2.EventoNovo);
        Assert.Empty(notif.Enviadas);
    }

    [Fact]
    public async Task IngestaoFormatoNovo_EstacaoPorCodigo()
    {
        var hoje = new DateOnly(2026, 12, 12);
        var estacoes = new EstacaoRepositorioFalso();
        var e = new EstacaoMeteorologica { Nome = "INAMET Lubango", Codigo = "INAMET-LUB", Provincia = Provincia.Huila };
        estacoes.Estacoes.Add(e);
        var obs = new ObservacaoRepositorioFalso();
        var proc = new EventoProcessor(estacoes, obs, new IngestaoChuvaIdempotenteTests.EventosFalsos(), new ApoliceRepositorioFalso(), new NotificacaoFalsa(),
            new FonteChuvaService(estacoes, new OpcoesCobertura()), new CasoRegistoFalso(), new RelogioFixo(hoje), new UnitOfWorkFalso());

        var r = await proc.ProcessarChuvaAsync(new ChuvaInametRequest(null, hoje, 3m, "ESTACAO", "INAMET-LUB"), OrigemDados.Inamet, CancellationToken.None);
        Assert.Equal(e.Id, r.EstacaoId);
        Assert.Single(estacoes.Estacoes);
    }
}
