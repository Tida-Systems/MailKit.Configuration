
using MailKit.Security;

namespace TidaSystems.MailKit.Configuration.Settings;

/// <summary>
/// Defines IMAP-specific connection settings.
/// </summary>
public sealed class InboxSettings
{
    /// <summary>
    /// Gets or sets the IMAP server hostname.
    /// </summary>
    public string? Host { get; set; }

    /// <summary>
    /// Gets or sets the IMAP server port.
    /// </summary>
    public int? Port { get; set; }

    /// <summary>
    /// Gets or sets the security options used when connecting.
    /// </summary>
    public SecureSocketOptions? SecureSocketOptions { get; set; }
}
