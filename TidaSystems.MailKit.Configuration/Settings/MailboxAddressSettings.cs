namespace TidaSystems.MailKit.Configuration.Settings;

/// <summary>
/// Defines a mailbox address with an optional display name.
/// </summary>
public sealed class MailboxAddressSettings
{
    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>SMTP authentication username override when used as a sender profile From address.</summary>
    public string? Username { get; set; }

    /// <summary>SMTP authentication password override when used as a sender profile From address.</summary>
    public string? Password { get; set; }

    /// <summary>SMTP connection overrides when used as a sender profile From address.</summary>
    public SmtpSettings? Smtp { get; set; }
}