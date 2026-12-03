namespace TidaSystems.MailKit.Configuration.Exceptions;

/// <summary>
/// Represents an invalid or incomplete MailKit configuration.
/// </summary>
public sealed class InvalidConfigurationException : Exception
{
    /// <summary>
    /// Gets the list of configuration errors.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// Initializes a new instance with a single configuration error.
    /// </summary>
    public InvalidConfigurationException(string error) : this([error])
    {
    }

    /// <summary>
    /// Initializes a new instance with multiple configuration errors.
    /// </summary>
    public InvalidConfigurationException(IEnumerable<string> errors) : this(errors?.ToArray() ?? throw new ArgumentNullException(nameof(errors)), true)
    {
    }

    private InvalidConfigurationException(string[] errors, bool _) : base(BuildMessage(errors))
    {
        if (errors.Length == 0)
        {
            throw new ArgumentException("At least one configuration error is required.", nameof(errors));
        }
        Errors = Array.AsReadOnly(errors);
    }

    private static string BuildMessage(string[] errors)
    {
        return $"Invalid MailKit configuration:{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(error => $"- {error}"))}";
    }
}