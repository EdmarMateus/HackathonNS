using System.Text;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CadeLabs.Api.Extensions;

public static class AuthenticationSetup
{
    public static byte[] AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["Authentication:Jwt:Key"];
        var key = string.IsNullOrWhiteSpace(configured)
            ? environment.IsDevelopment()
                ? Encoding.UTF8.GetBytes("tests-only-signing-key-with-more-than-32-bytes-0001")
                : RandomNumberGenerator.GetBytes(48)
            : Encoding.UTF8.GetBytes(configured);
        if (key.Length < 32) throw new InvalidOperationException("Authentication__Jwt__Key deve ter pelo menos 32 bytes.");
        services.AddSingleton(new JwtKey(key));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = configuration["Authentication:Jwt:Issuer"] ?? "cadelabs",
                ValidateAudience = true,
                ValidAudience = configuration["Authentication:Jwt:Audience"] ?? "cadelabs-frontend",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                RoleClaimType = System.Security.Claims.ClaimTypes.Role
            };
        });
        services.AddAuthorization();
        return key;
    }
}

public sealed record JwtKey(byte[] Value);
