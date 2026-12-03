
using System.Net.Security;
using System.Security.Authentication;
using MimeKit;

namespace TidaSystems.MailKit.Configuration.Settings;

/// <summary>
/// Defines the settings for a MailKit account.
/// </summary>
public class AccountSettings
{
    /// <summary>
    /// Gets or sets the authentication username.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the authentication password.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets the OAuth2 access token.
    /// </summary>
    public string? OAuthToken { get; set; }

    /// <summary>
    /// Gets or sets the sender email alias.
    /// </summary>
    public string? Alias { get; set; }

    /// <summary>
    /// Gets or sets the sender display name.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the allowed authentication mechanisms.
    /// </summary>
    public string[]? AuthenticationMechanisms { get; set; }

    /// <summary>
    /// Gets or sets the default reply-to addresses.
    /// </summary>
    public string[]? ReplyTo { get; set; }

    /// <summary>
    /// Gets or sets the default recipients.
    /// </summary>
    public string[]? To { get; set; }

    /// <summary>
    /// Gets or sets the default carbon-copy recipients.
    /// </summary>
    public string[]? Cc { get; set; }

    /// <summary>
    /// Gets or sets the default blind carbon-copy recipients.
    /// </summary>
    public string[]? Bcc { get; set; }

    /// <summary>
    /// Gets or sets the default message importance.
    /// </summary>
    public MessageImportance? Importance { get; set; }

    /// <summary>
    /// Gets or sets the default message priority.
    /// </summary>
    public MessagePriority? Priority { get; set; }

    /// <summary>
    /// Gets or sets the default X-Priority header value.
    /// </summary>
    public XMessagePriority? XPriority { get; set; }

    /// <summary>
    /// Gets or sets the network operation timeout, in milliseconds.
    /// </summary>
    public int? Timeout { get; set; }

    /// <summary>
    /// Gets or sets the local network endpoint.
    /// </summary>
    public LocalEndPointSettings? LocalEndPoint { get; set; }

    /// <summary>
    /// Gets or sets whether TLS certificate revocation checking is enabled.
    /// </summary>
    public bool? CheckCertificateRevocation { get; set; }

    /// <summary>
    /// Gets or sets the allowed SSL/TLS protocols.
    /// </summary>
    public SslProtocols? SslProtocols { get; set; }

    /// <summary>
    /// Gets or sets the allowed TLS cipher suites.
    /// </summary>
    public TlsCipherSuite[]? SslCipherSuitesPolicy { get; set; }

    /// <summary>
    /// Gets or sets the client certificates used for TLS authentication.
    /// </summary>
    public CertificateFileSettings[]? ClientCertificates { get; set; }

    /// <summary>
    /// Gets or sets the proxy client configuration.
    /// </summary>
    public ProxyClientSettings? ProxyClient { get; set; }

    /// <summary>
    /// Gets or sets the protocol logging file path.
    /// </summary>
    public string? ProtocolLogPath { get; set; }

    /// <summary>
    /// Gets or sets the SMTP configuration.
    /// </summary>
    public SmtpSettings? Smtp { get; set; }

    /// <summary>
    /// Gets or sets the POP3 configuration.
    /// </summary>
    public InboxSettings? Pop3 { get; set; }

    /// <summary>
    /// Gets or sets the IMAP configuration.
    /// </summary>
    public InboxSettings? Imap { get; set; }
}
