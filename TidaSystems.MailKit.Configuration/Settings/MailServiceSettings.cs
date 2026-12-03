
namespace TidaSystems.MailKit.Configuration.Settings;

/// <summary>
/// Defines the global MailKit configuration and named accounts.
/// </summary>
public sealed class MailServiceSettings : AccountSettings
{
    /// <summary>
    /// Gets or sets the named account configurations.
    /// </summary>
    public Dictionary<string, AccountSettings>? Accounts { get; set; }
}
