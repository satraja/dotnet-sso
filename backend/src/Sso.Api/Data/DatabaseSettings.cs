using Npgsql;

namespace Sso.Api.Data;

public static class DatabaseSettings
{
    private const string PasswordKey = "DB_PASSWORD";

    /// <summary>
    /// Combines the "Sso" connection string with the password from the DB_PASSWORD environment
    /// variable. In Development, the password can come from backend/.env instead.
    /// </summary>
    public static string GetSsoConnectionString(this WebApplicationBuilder builder)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            builder.Configuration.GetConnectionString("Sso")
            ?? throw new InvalidOperationException("Connection string 'Sso' is not configured."));

        var password = builder.Configuration[PasswordKey];
        if (string.IsNullOrEmpty(password) && builder.Environment.IsDevelopment())
            password = ReadFromEnvFile(builder.Environment.ContentRootPath);
        if (!string.IsNullOrEmpty(password))
            connection.Password = password;

        return connection.ConnectionString;
    }

    private static string? ReadFromEnvFile(string contentRoot)
    {
        var path = Path.Combine(contentRoot, "..", "..", ".env");
        if (!File.Exists(path))
            return null;

        return File.ReadLines(path)
            .Select(line => line.Split('=', 2))
            .Where(parts => parts.Length == 2 && parts[0].Trim() == PasswordKey)
            .Select(parts => parts[1].Trim())
            .LastOrDefault();
    }
}
