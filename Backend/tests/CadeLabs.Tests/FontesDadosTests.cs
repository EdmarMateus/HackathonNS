using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

/// <summary>Fontes trocáveis por dados: quem serve cada papel e a alteração de estado auditada.</summary>
public class FontesDadosTests
{
    private static (FontesObservacoesFalsos Repo, FonteDados Inamet, FonteDados Chirps, FonteDados Era5) Montar()
    {
        var repo = new FontesObservacoesFalsos();
        var inamet = new FonteDados { Codigo = "INAMET", Nome = "Estações INAMET", Papel = PapelFonte.Principal, Estado = EstadoFonte.Provisoria, Activa = false };
        var chirps = new FonteDados { Codigo = "CHIRPS", Nome = "CHIRPS v3", Papel = PapelFonte.Principal, Estado = EstadoFonte.Provisoria, Activa = true };
        var era5 = new FonteDados { Codigo = "ERA5LAND", Nome = "ERA5-Land", Papel = PapelFonte.Confirmacao, Estado = EstadoFonte.Provisoria, Activa = true };
        repo.Fontes.AddRange([inamet, chirps, era5]);
        foreach (var (f, papel, prio) in new[] { (inamet, PapelFonte.Principal, 1), (chirps, PapelFonte.Principal, 2), (era5, PapelFonte.Confirmacao, 1), (era5, PapelFonte.Contingencia, 1) })
            repo.Atribuicoes.Add(new AtribuicaoFonte { Provincia = Provincia.Huila, RegiaoClimatica = RegiaoClimatica.CentroSul, FonteDadosId = f.Id, Papel = papel, Prioridade = prio });
        return (repo, inamet, chirps, era5);
    }

    private static FonteDadosService Servico(FontesObservacoesFalsos repo, AuditoriaFalsa auditoria, PerfilActor perfil = PerfilActor.FuncionarioNossa) =>
        new(repo, repo, repo, repo, repo, repo, repo, auditoria, new ActorFalso(perfil), new RelogioFixo(new DateOnly(2026, 6, 1)), new OpcoesObservacoes(), new UnitOfWorkFalso());

    [Fact]
    public async Task ComInametInactivo_OChirpsEOPrincipal_ActivarOInametPassaOPrincipal()
    {
        var (repo, inamet, _, _) = Montar();
        var servico = Servico(repo, new AuditoriaFalsa());

        var antes = await servico.ListAtribuicoesAsync(null, Provincia.Huila, CancellationToken.None);
        Assert.Equal("CHIRPS", antes.Single(a => a.Papel == PapelFonte.Principal && a.Efectiva).FonteCodigo);

        await servico.AlterarEstadoAsync(inamet.Id, new AlterarEstadoFonteRequest(true, null, null, "Série INAMET recebida."), CancellationToken.None);

        var depois = await servico.ListAtribuicoesAsync(null, Provincia.Huila, CancellationToken.None);
        Assert.Equal("INAMET", depois.Single(a => a.Papel == PapelFonte.Principal && a.Efectiva).FonteCodigo);
        Assert.Equal("ERA5LAND", depois.Single(a => a.Papel == PapelFonte.Contingencia && a.Efectiva).FonteCodigo);
    }

    [Theory]
    [InlineData(EstadoFonte.Quarentena, PapelFonte.Principal, false)]
    [InlineData(EstadoFonte.Sombra, PapelFonte.Principal, false)]
    [InlineData(EstadoFonte.Provisoria, PapelFonte.Principal, true)]
    [InlineData(EstadoFonte.Homologada, PapelFonte.Principal, true)]
    [InlineData(EstadoFonte.Quarentena, PapelFonte.Confirmacao, false)]
    [InlineData(EstadoFonte.Sombra, PapelFonte.Confirmacao, true)]
    public void SoFontesForaDeQuarentenaESombraDecidem(EstadoFonte estado, PapelFonte papel, bool esperado) =>
        Assert.Equal(esperado, ResolucaoFontes.Elegivel(new FonteDados { Estado = estado, Activa = true }, papel));

    [Fact]
    public void FonteInactivaNuncaServe() =>
        Assert.False(ResolucaoFontes.Elegivel(new FonteDados { Estado = EstadoFonte.Homologada, Activa = false }, PapelFonte.Principal));

    [Fact]
    public async Task AlterarEstado_RegistaAntesEDepoisEMotivo()
    {
        var (repo, _, chirps, _) = Montar();
        var auditoria = new AuditoriaFalsa();

        var r = await Servico(repo, auditoria).AlterarEstadoAsync(chirps.Id,
            new AlterarEstadoFonteRequest(null, EstadoFonte.Homologada, null, "Erro medido na região R6."), CancellationToken.None);

        Assert.Equal(EstadoFonte.Homologada, r.Estado);
        Assert.True(r.Activa); // omitido: fica como estava
        var registo = Assert.Single(auditoria.Registos);
        Assert.Equal(AccoesAuditoria.AlterarEstadoFonte, registo.Accao);
        Assert.Equal("Antes: Principal · Provisória · activa. Depois: Principal · Homologada · activa. Motivo: Erro medido na região R6.", registo.Detalhe);
    }

    [Fact]
    public async Task AlterarEstado_SemMotivoOuSemAlteracoes_ERecusado()
    {
        var (repo, _, chirps, _) = Montar();
        var servico = Servico(repo, new AuditoriaFalsa());

        var semMotivo = await Assert.ThrowsAsync<ValidacaoException>(() =>
            servico.AlterarEstadoAsync(chirps.Id, new AlterarEstadoFonteRequest(false, null, null, " "), CancellationToken.None));
        var vazio = await Assert.ThrowsAsync<ValidacaoException>(() =>
            servico.AlterarEstadoAsync(chirps.Id, new AlterarEstadoFonteRequest(null, null, null, "x"), CancellationToken.None));

        Assert.Equal("MOTIVO_OBRIGATORIO", semMotivo.Codigo);
        Assert.Equal("SEM_ALTERACOES", vazio.Codigo);
        Assert.True(chirps.Activa);
    }

    [Fact]
    public async Task InspectorNaoPodeAlterarEstado()
    {
        var (repo, _, chirps, _) = Montar();
        await Assert.ThrowsAsync<AccaoNaoPermitidaException>(() => Servico(repo, new AuditoriaFalsa(), PerfilActor.Inspector)
            .AlterarEstadoAsync(chirps.Id, new AlterarEstadoFonteRequest(false, null, null, "x"), CancellationToken.None));
    }
}
