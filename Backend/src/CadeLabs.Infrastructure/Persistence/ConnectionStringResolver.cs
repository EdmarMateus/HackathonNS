using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CadeLabs.Infrastructure.Persistence;

public static class ConnectionStringResolver
{
    public static string Resolve(IConfiguration configuration)
    {
        var raw = configuration["DATABASE_URL"] ?? configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException(
                "Base de dados não configurada. Defina DATABASE_URL (Render) ou ConnectionStrings:Default (local, via user-secrets).");

        return raw.StartsWith("postgres", StringComparison.OrdinalIgnoreCase)
            ? FromUrl(raw)
            : raw;
    }

    private static string FromUrl(string url)
    {
        var uri = new Uri(url);
        var credentials = uri.UserInfo.Split(':', 2);

        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = Uri.UnescapeDataString(credentials[1]),
            SslMode = SslMode.Prefer
        }.ConnectionString;
    }
}