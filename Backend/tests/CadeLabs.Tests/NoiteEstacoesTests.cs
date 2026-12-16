using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Application.Volume;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

/// <summary>T8 da noite (restos do P1f): estado das estações, qualidade e Suspeito fora das pêntadas.</summary>
public class NoiteEstacoesTests
{
    private static ObservacaoLeve Obs(int dia, decimal? mm, QualidadeObservacao q = QualidadeObservacao.Actualizado) =>
        new(Guid.Empty, Guid.Empty, Guid.Empty, new DateOnly(2026, 1, dia), new DateOnly(2026, 1, dia), Granularidade.Diaria, mm, DateTime.UtcNow, q);

    [Fact]
    public void Suspeito_NaoEntraNasPentadas()
    {
        var r = RecalcularPentadasExecutor.EntramNasPentadas([Obs(1, 3m), Obs(2, 0m, QualidadeObservacao.Suspeito), Obs(3, 1m)]);
        Assert.Equal(2, r.Count);
        Assert.DoesNotContain(r, o => o.Qualidade == QualidadeObservacao.Suspeito);
    }

    [Fact]
    public void Qualidade_ContaSuspeitosAParte_ECompletude()
    {
        var q = EstacaoNossaService.Qualidade(Guid.Empty, new(2026, 1, 1), new(2026, 1, 10),
            [Obs(1, 3m), Obs(2, 0m, QualidadeObservacao.Suspeito), Obs(3, null, QualidadeObservacao.EmFalta), Obs(4, 1m)]);
        Assert.Equal(10, q.DiasJanela);
        Assert.Equal(2, q.DiasComValor);
        Assert.Equal(20.0m, q.CompletudePct);
        Assert.Equal(1, q.Suspeitos);
    }

    [Fact]
    public async Task MudarEstado_ExigeMotivo_FundirExigeOutraEstacao_EAudita()
    {
        var repo = new FontesObservacoesFalsos();
        var a = new LocalObservacao { Tipo = TipoLocalObservacao.Estacao, Codigo = "A" };
        var b = new LocalObservacao { Tipo = TipoLocalObservacao.Estacao, Codigo = "B" };
        repo.Locais.AddRange([a, b]);
        var aud = new AuditoriaFalsa();
        var s = new EstacaoNossaService(repo, null!, aud, new RelogioFixo(new(2026, 12, 16)), new UnitOfWorkFalso());

        await Assert.ThrowsAsync<ValidacaoException>(() => s.MudarEstadoAsync(a.Id, new(EstadoLocalObservacao.Suspensa, ""), default));
        await Assert.ThrowsAsync<ValidacaoException>(() => s.MudarEstadoAsync(a.Id, new(EstadoLocalObservacao.Fundida, "duplicado", a.Id), default));
        var r = await s.MudarEstadoAsync(a.Id, new(EstadoLocalObservacao.Fundida, "Duplicado da estação B", b.Id), default);
        Assert.Equal(b.Id, r.FundidaEmId);
        Assert.Contains(aud.Registos, x => x.Detalhe.StartsWith("Estado: Validado → Fundida"));
        await Assert.ThrowsAsync<ConflitoException>(() => s.MudarEstadoAsync(a.Id, new(EstadoLocalObservacao.Validado, "desfazer"), default));
        Assert.Single(await s.ListAsync(null, EstadoLocalObservacao.Validado, default));
    }
}
