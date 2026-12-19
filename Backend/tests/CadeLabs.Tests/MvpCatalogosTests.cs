using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

public class MvpCatalogosTests
{
    [Fact]
    public void ProvinciasSuportadas_ApenasTresDoMvp()
    {
        Assert.Equal(
            [Provincia.IcoloEBengo, Provincia.Huila, Provincia.CuanzaSul],
            CatalogoProvincias.Suportadas);
    }

    [Fact]
    public void CulturasActivas_AsTresComAptidaoDoGgpn_AsOutrasInactivas()
    {
        Assert.Equal([Cultura.Milho, Cultura.Feijao, Cultura.BatataDoce], CatalogoCulturas.Suportadas);
        Assert.Equal(Enum.GetValues<Cultura>().Length, CatalogoCulturas.Todas.Count);
        Assert.All(CatalogoCulturas.Todas, c => Assert.Equal(c.Cultura is Cultura.Milho or Cultura.Feijao or Cultura.BatataDoce, c.Ativa));
        Assert.Equal("Ginguba", Cultura.Amendoim.GetDescription());
    }

    [Fact]
    public void Municipios_AgrupadosPorProvincia_ENormalizados()
    {
        Assert.Equal(["Calulo", "Cela", "Gabela", "Mussende"], CatalogoMunicipios.De(Provincia.CuanzaSul));
        Assert.Equal(["Caconda", "Chipindo", "Dongo", "Libongue", "Mapunda", "Quipindo"], CatalogoMunicipios.De(Provincia.Huila));
        Assert.Equal(["Quiminha", "Zango"], CatalogoMunicipios.De(Provincia.IcoloEBengo));

        Assert.Equal("Calulo", CatalogoMunicipios.NormalizarOuNull(Provincia.CuanzaSul, "  calulo "));
        Assert.Equal("Mapunda", CatalogoMunicipios.NormalizarOuNull(Provincia.Huila, "MAPUNDA"));
        Assert.Null(CatalogoMunicipios.NormalizarOuNull(Provincia.Huila, "Zango"));
        Assert.Null(CatalogoMunicipios.NormalizarOuNull(Provincia.IcoloEBengo, "Lubango"));
    }

    [Fact]
    public void LocalizacaoValidator_AceitaMvp_ERecusaForaDoAmbito()
    {
        var ok = LocalizacaoValidator.ValidateAndNormalize(new LocalizacaoRequest(
            Provincia.CuanzaSul, "calulo", null, null, null, null, null, null));
        Assert.Equal(Provincia.CuanzaSul, ok.Provincia);
        Assert.Equal("Calulo", ok.Municipio);

        Assert.Throws<DomainException>(() => LocalizacaoValidator.ValidateAndNormalize(
            new LocalizacaoRequest(Provincia.Huambo, "Huambo", null, null, null, null, null, null)));

        Assert.Throws<DomainException>(() => LocalizacaoValidator.ValidateAndNormalize(
            new LocalizacaoRequest(Provincia.Huila, "Lubango", null, null, null, null, null, null)));
    }
}
