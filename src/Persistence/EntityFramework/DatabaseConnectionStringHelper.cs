// <copyright file="DatabaseConnectionStringHelper.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.EntityFramework;

using System.Text.RegularExpressions;

/// <summary>
/// Shared helper to apply the <c>DB_HOST</c>, <c>DB_ADMIN_USER</c> and <c>DB_ADMIN_PW</c>
/// environment variables to a connection string.
/// When the variables are not set (or empty), the connection string is left unchanged,
/// so the default password <c>admin</c> keeps working and existing databases are unaffected.
/// </summary>
public static partial class DatabaseConnectionStringHelper
{
    /// <summary>
    /// Gets the environment variable name for the database host.
    /// </summary>
    public static string DbHostVariableName { get; } = "DB_HOST";

    /// <summary>
    /// Gets the environment variable name for the admin user.
    /// </summary>
    public static string DbAdminUserVariableName { get; } = "DB_ADMIN_USER";

    /// <summary>
    /// Gets the environment variable name for the admin password.
    /// </summary>
    public static string DbAdminPasswordVariableName { get; } = "DB_ADMIN_PW";

    /// <summary>
    /// Applies the environment variables to the connection string of the specified setting, in place.
    /// </summary>
    /// <param name="setting">The setting to adjust.</param>
    public static void ApplyEnvironmentVariables(ConnectionSetting setting)
    {
        if (setting.ConnectionString is null)
        {
            return;
        }

        setting.ConnectionString = ApplyEnvironmentVariables(setting.ConnectionString);
    }

    /// <summary>
    /// Applies the environment variables to the specified connection string.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The adjusted connection string.</returns>
    public static string ApplyEnvironmentVariables(string connectionString)
    {
        if (Environment.GetEnvironmentVariable(DbHostVariableName) is { } dbHost
            && !string.IsNullOrEmpty(dbHost))
        {
            connectionString = ServerRegex().Replace(connectionString, $"Server={dbHost};");
        }

        if (connectionString.Contains("User Id=postgres;", StringComparison.Ordinal))
        {
            if (Environment.GetEnvironmentVariable(DbAdminUserVariableName) is { } dbAdminUser
                && !string.IsNullOrEmpty(dbAdminUser))
            {
                connectionString = connectionString.Replace("User Id=postgres;", $"User Id={dbAdminUser};", StringComparison.Ordinal);
            }

            if (Environment.GetEnvironmentVariable(DbAdminPasswordVariableName) is { } dbAdminPassword
                && !string.IsNullOrEmpty(dbAdminPassword))
            {
                connectionString = connectionString.Replace("Password=admin;", $"Password={dbAdminPassword};", StringComparison.Ordinal);
            }
        }

        return LimitPoolSize(connectionString);
    }

    /// <summary>
    /// Adds a <c>Maximum Pool Size</c> to the connection string when it has none.
    /// Each role has its own connection pool and Npgsql allows 100 connections per pool by default,
    /// which is more than a small PostgreSQL server accepts in total.
    /// The limit can be set with <c>DB_MAX_POOL</c> (default 6).
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The connection string with a pool limit.</returns>
    private static string LimitPoolSize(string connectionString)
    {
        if (connectionString.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Max Pool Size", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var limit = int.TryParse(Environment.GetEnvironmentVariable("DB_MAX_POOL"), out var value) && value > 0 ? value : 6;
        var separator = connectionString.EndsWith(';') ? string.Empty : ";";
        return $"{connectionString}{separator}Maximum Pool Size={limit};";
    }

    [GeneratedRegex("Server=[^;]+;")]
    private static partial Regex ServerRegex();
}
