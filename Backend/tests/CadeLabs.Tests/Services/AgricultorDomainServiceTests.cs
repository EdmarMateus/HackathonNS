using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Services;

namespace CadeLabs.Tests.Services;

public sealed class AgricultorDomainServiceTests
{
    [Theory]
    [InlineData("", "923123456", null)]
    [InlineData("A", "923123456", null)]
    [InlineData("Agricultor", "abc1234", null)]
    [InlineData("Agricultor", "923123456", "invalid-email")]
    [InlineData("Agricultor", "12+3456789", null)]
    public void CriarRejeitaDadosInvalidos(string nome, string telefone, string? email) =>
        Assert.Throws<ViolacaoDeInvarianteException>(() => new AgricultorDomainService().Criar(nome, telefone, email));

    [Fact]
    public void ActualizarValidaAntesDeAlterarAEntidade()
    {
        var servico = new AgricultorDomainService();
        var agricultor = servico.Criar("Nome Original", "923123456", null);
        var nomeOriginal = agricultor.Nome;

        Assert.Throws<ViolacaoDeInvarianteException>(() => servico.Actualizar(agricultor, "Nome Novo", "telefone-invalido", null));

        Assert.Equal(nomeOriginal, agricultor.Nome);
    }
}
