namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>Base error of this library; every failure carries a stable machine-readable <see cref="Code"/>.</summary>
public sealed class MigrationException : ArgumentException
{
    /// <summary>The code used when none is given.</summary>
    public const string DefaultCode = "migration_error";

    private const int MaxMessageLength = 200;

    /// <summary>Creates an error with the default code.</summary>
    public MigrationException()
        : this(DefaultCode, "migration error")
    {
    }

    /// <summary>Creates an error with the default code and a message.</summary>
    /// <param name="message">The message, cut to 200 characters.</param>
    public MigrationException(string message)
        : this(DefaultCode, message)
    {
    }

    /// <summary>Creates an error with the default code, a message and a cause.</summary>
    /// <param name="message">The message, cut to 200 characters.</param>
    /// <param name="innerException">The cause.</param>
    public MigrationException(string message, Exception innerException)
        : base(Cap(message), innerException)
    {
        Code = DefaultCode;
    }

    /// <summary>Creates an error with a code and a message.</summary>
    /// <param name="code">Stable machine-readable code.</param>
    /// <param name="message">The message, cut to 200 characters.</param>
    public MigrationException(string code, string message)
        : base(Cap(message))
    {
        Code = code;
    }

    /// <summary>Stable machine-readable code of the failure.</summary>
    public string Code { get; }

    private static string Cap(string message) =>
        message.Length <= MaxMessageLength ? message : message[..MaxMessageLength];
}
