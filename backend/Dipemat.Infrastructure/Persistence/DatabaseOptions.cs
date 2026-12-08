using System.ComponentModel.DataAnnotations;
using Npgsql;

namespace Dipemat.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public const string ConnectionStringKey = SectionName + ":" + nameof(ConnectionString);

    [Required(ErrorMessage = ConnectionStringKey + " is required.")]
    public string? ConnectionString { get; set; }

    /// <summary>
    /// True when the value parses and names a host. The parser's exception is swallowed on purpose:
    /// it can repeat parts of the value, which may hold the password.
    /// </summary>
    internal static bool IsWellFormed(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true; // reported by [Required]
        }

        try
        {
            return !string.IsNullOrWhiteSpace(new NpgsqlConnectionStringBuilder(value).Host);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or KeyNotFoundException)
        {
            return false;
        }
    }
}
