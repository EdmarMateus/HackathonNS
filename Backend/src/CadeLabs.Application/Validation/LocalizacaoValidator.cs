using CadeLabs.Application.DTOs.Request;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Validation;

public static class LocalizacaoValidator
{
    public static Localizacao ValidateAndNormalize(LocalizacaoRequest request)
    {
        if (!Enum.IsDefined(request.Provincia) || !CatalogoProvincias.Suportada(request.Provincia))
            throw new DomainException("A província é inválida ou está fora do âmbito actual (Cuanza Sul, Huíla, Icolo e Bengo).");

        var municipio = CatalogoMunicipios.NormalizarOuNull(request.Provincia, request.Municipio);
        if (municipio is null)
            throw new DomainException($"Seleccione um município válido para {CatalogoProvincias.Obter(request.Provincia).Nome}: {string.Join(", ", CatalogoMunicipios.De(request.Provincia))}.");

        var comuna = NormalizarOpcional(request.Comuna, 100, "A comuna deve ter no máximo 100 caracteres.");
        var referencia = NormalizarOpcional(request.Referencia, 300, "A referência deve ter no máximo 300 caracteres.");

        var temLatitude = request.Latitude is not null;
        var temLongitude = request.Longitude is not null;

        if (temLatitude != temLongitude)
            throw new DomainException("Informe latitude e longitude em conjunto.");

        if (temLatitude)
        {
            if (request.Latitude < LimitesAngola.MinLatitude || request.Latitude > LimitesAngola.MaxLatitude
                || request.Longitude < LimitesAngola.MinLongitude || request.Longitude > LimitesAngola.MaxLongitude)
                throw new DomainException("As coordenadas estão fora de Angola.");

            if (request.Origem is null || !Enum.IsDefined(request.Origem.Value))
                throw new DomainException("Indique a origem das coordenadas.");

            if (request.PrecisaoMetros is < 0)
                throw new DomainException("A precisão deve ser maior ou igual a zero.");
        }
        else if (request.Origem is not null || request.PrecisaoMetros is not null)
        {
            throw new DomainException("Informe as coordenadas ou remova a origem e a precisão.");
        }

        return new Localizacao
        {
            Provincia = request.Provincia,
            Municipio = municipio,
            Comuna = comuna,
            Referencia = referencia,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            PrecisaoMetros = request.PrecisaoMetros,
            Origem = request.Origem
        };
    }

    private static string? NormalizarOpcional(string? valor, int maxLength, string mensagem)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;

        var normalizado = valor.Trim();
        if (normalizado.Length > maxLength)
            throw new DomainException(mensagem);

        return normalizado;
    }
}
