
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Security.Cryptography.X509Certificates;
using TidaSystems.MailKit.Configuration.Exceptions;
using TidaSystems.MailKit.Configuration.Helpers;
using TidaSystems.MailKit.Configuration.Settings;

namespace TidaSystems.MailKit.Configuration;

/// <summary>
/// Creates, configures, connects, and authenticates SMTP, IMAP, and POP3 clients.
/// </summary>
public sealed class MailTidaFactory
{
    private readonly MailTidaConfiguration configuration;

    internal MailTidaFactory(MailTidaConfiguration configuration)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Creates, configures, connects, and optionally authenticates an SMTP client.
    /// </summary>
    /// <param name="account">The optional named account. When omitted, the global settings are used.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A connected SMTP client owned by the caller.</returns>
    public async Task<SmtpClient> CreateSmtpClientAsync(string? account = null, CancellationToken ct = default)
    {
        AccountSettings settings = ResolveAccount(account);
        SmtpSettings smtp = settings.Smtp ?? throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': SMTP is not configured.");
        string host = RequireHost(smtp.Host, account, "SMTP");
        IProtocolLogger protocolLogger = CreateProtocolLogger(settings, account);
        ConfiguredSmtpClient client;
        try
        {
            client = new ConfiguredSmtpClient(protocolLogger);
        }
        catch
        {
            protocolLogger.Dispose();
            throw;
        }
        try
        {
            MailClientSetup.ApplySettings(client, settings, client.AddCertificate);
            if (smtp.LocalDomain is not null)
            {
                client.LocalDomain = smtp.LocalDomain;
            }
            if (smtp.RequireTLS.HasValue)
            {
                client.RequireTLS = smtp.RequireTLS.Value;
            }
            await client.ConnectAsync(host, smtp.Port ?? 0, smtp.SecureSocketOptions ?? SecureSocketOptions.Auto, ct);
            await MailClientSetup.AuthenticateAsync(client, settings, ct);
            return client;
        }
        catch
        {
            try
            {
                await client.DisposeAsync();
            }
            catch
            {
                // Preserve the original exception.
            }
            throw;
        }
    }

    /// <summary>
    /// Creates, configures, connects, and optionally authenticates an IMAP client.
    /// </summary>
    /// <param name="account">The optional named account. When omitted, the global settings are used.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A connected IMAP client owned by the caller.</returns>
    public async Task<ImapClient> CreateImapClientAsync(string? account = null, CancellationToken ct = default)
    {
        AccountSettings settings = ResolveAccount(account);
        InboxSettings imap = settings.Imap ?? throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': IMAP is not configured.");
        string host = RequireHost(imap.Host, account, "IMAP");
        IProtocolLogger protocolLogger = CreateProtocolLogger(settings, account);
        ConfiguredImapClient client;
        try
        {
            client = new ConfiguredImapClient(protocolLogger);
        }
        catch
        {
            protocolLogger.Dispose();
            throw;
        }
        try
        {
            MailClientSetup.ApplySettings(client, settings, client.AddCertificate);
            await client.ConnectAsync(host, imap.Port ?? 0, imap.SecureSocketOptions ?? SecureSocketOptions.Auto, ct);
            await MailClientSetup.AuthenticateAsync(client, settings, ct);
            return client;
        }
        catch
        {
            try
            {
                await client.DisposeAsync();
            }
            catch
            {
                // Preserve the original exception.
            }
            throw;
        }
    }

    /// <summary>
    /// Creates, configures, connects, and optionally authenticates a POP3 client.
    /// </summary>
    /// <param name="account">The optional named account. When omitted, the global settings are used.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A connected POP3 client owned by the caller.</returns>
    public async Task<Pop3Client> CreatePop3ClientAsync(string? account = null, CancellationToken ct = default)
    {
        AccountSettings settings = ResolveAccount(account);
        InboxSettings pop3 = settings.Pop3 ?? throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': POP3 is not configured.");
        string host = RequireHost(pop3.Host, account, "POP3");
        IProtocolLogger protocolLogger = CreateProtocolLogger(settings, account);
        ConfiguredPop3Client client;
        try
        {
            client = new ConfiguredPop3Client(protocolLogger);
        }
        catch
        {
            protocolLogger.Dispose();
            throw;
        }
        try
        {
            MailClientSetup.ApplySettings(client, settings, client.AddCertificate);
            await client.ConnectAsync(host, pop3.Port ?? 0, pop3.SecureSocketOptions ?? SecureSocketOptions.Auto, ct);
            await MailClientSetup.AuthenticateAsync(client, settings, ct);
            return client;
        }
        catch
        {
            try
            {
                await client.DisposeAsync();
            }
            catch
            {
                // Preserve the original exception.
            }
            throw;
        }
    }

    /// <summary>
    /// Creates a MIME message using the default message settings of the specified account.
    /// </summary>
    /// <param name="account">The optional named account. When omitted, the global settings are used.</param>
    /// <returns>A new MIME message with the configured sender, recipients, and priority headers.</returns>
    public MimeMessage CreateMessage(string? account = null)
    {
        AccountSettings settings = ResolveAccount(account);
        MimeMessage message = new();
        if (!string.IsNullOrWhiteSpace(settings.Alias))
        {
            try
            {
                MailboxAddress sender = MailboxAddress.Parse(settings.Alias);
                message.From.Add(new MailboxAddress(settings.Name ?? string.Empty, sender.Address));
            }
            catch (ParseException)
            {
                throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': Alias must contain a valid email address.");
            }
        }
        else if (!string.IsNullOrWhiteSpace(settings.Username) && MailboxAddress.TryParse(new ParserOptions { AllowAddressesWithoutDomain = false }, settings.Username, out MailboxAddress? sender))
        {
            message.From.Add(new MailboxAddress(settings.Name ?? string.Empty, sender.Address));
        }

        AddAddresses(message.ReplyTo, settings.ReplyTo, account, "ReplyTo");
        AddAddresses(message.To, settings.To, account, "To");
        AddAddresses(message.Cc, settings.Cc, account, "Cc");
        AddAddresses(message.Bcc, settings.Bcc, account, "Bcc");
        if (settings.Importance.HasValue)
        {
            message.Importance = settings.Importance.Value;
        }
        if (settings.Priority.HasValue)
        {
            message.Priority = settings.Priority.Value;
        }
        if (settings.XPriority.HasValue)
        {
            message.XPriority = settings.XPriority.Value;
        }
        return message;
    }

    private AccountSettings ResolveAccount(string? account)
    {
        MailServiceSettings settings = configuration.Current ?? throw new InvalidConfigurationException("MailKit configuration is not available. Add the 'MailKit' section to appsettings.json.");
        if (string.IsNullOrWhiteSpace(account))
        {
            return settings;
        }
        return settings.Accounts is not null && settings.Accounts.TryGetValue(account, out AccountSettings? resolved) ? resolved : throw new KeyNotFoundException($"MailKit account '{account}' was not found in 'MailKit:Accounts'.");
    }

    private static IProtocolLogger CreateProtocolLogger(AccountSettings settings, string? account)
    {
        if (string.IsNullOrWhiteSpace(settings.ProtocolLogPath))
        {
            return new NullProtocolLogger();
        }
        try
        {
            return new ProtocolLogger(settings.ProtocolLogPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': ProtocolLogPath cannot be opened: {exception.Message}");
        }
    }

    private static string RequireHost(string? host, string? account, string protocol)
    {
        return string.IsNullOrWhiteSpace(host) ? throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': {protocol}.Host is required.") : host;
    }

    private static string GetAccountName(string? account)
    {
        return string.IsNullOrWhiteSpace(account) ? "Default" : account;
    }

    private static void AddAddresses(InternetAddressList destination, string[]? addresses, string? account, string property)
    {
        if (addresses is null)
        {
            return;
        }
        for (int i = 0; i < addresses.Length; i++)
        {
            try
            {
                destination.Add(MailboxAddress.Parse(addresses[i]));
            }
            catch (Exception) when (addresses[i] is null)
            {
                throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': {property}[{i}] must contain a valid email address.");
            }
            catch (ParseException)
            {
                throw new InvalidConfigurationException($"MailKit account '{GetAccountName(account)}': {property}[{i}] must contain a valid email address.");
            }
        }
    }

    private sealed class ConfiguredSmtpClient(IProtocolLogger logger) : SmtpClient(logger)
    {
        private readonly List<X509Certificate2> certificates = [];
        private int certificatesDisposed;

        internal void AddCertificate(X509Certificate2 certificate)
        {
            certificates.Add(certificate);
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing && Interlocked.Exchange(ref certificatesDisposed, 1) == 0)
                {
                    foreach (X509Certificate2 certificate in certificates)
                    {
                        certificate.Dispose();
                    }
                    certificates.Clear();
                }
            }
        }
    }

    private sealed class ConfiguredImapClient(IProtocolLogger logger) : ImapClient(logger)
    {
        private readonly List<X509Certificate2> certificates = [];
        private int certificatesDisposed;

        internal void AddCertificate(X509Certificate2 certificate)
        {
            certificates.Add(certificate);
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing && Interlocked.Exchange(ref certificatesDisposed, 1) == 0)
                {
                    foreach (X509Certificate2 certificate in certificates)
                    {
                        certificate.Dispose();
                    }
                    certificates.Clear();
                }
            }
        }
    }

    private sealed class ConfiguredPop3Client(IProtocolLogger logger) : Pop3Client(logger)
    {
        private readonly List<X509Certificate2> certificates = [];
        private int certificatesDisposed;

        internal void AddCertificate(X509Certificate2 certificate)
        {
            certificates.Add(certificate);
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing && Interlocked.Exchange(ref certificatesDisposed, 1) == 0)
                {
                    foreach (X509Certificate2 certificate in certificates)
                    {
                        certificate.Dispose();
                    }
                    certificates.Clear();
                }
            }
        }
    }
}
