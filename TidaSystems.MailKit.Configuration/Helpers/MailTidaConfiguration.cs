
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using MimeKit;
using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography.X509Certificates;
using TidaSystems.MailKit.Configuration.Exceptions;
using TidaSystems.MailKit.Configuration.Settings;

namespace TidaSystems.MailKit.Configuration.Helpers;

/// <summary>
/// Manages MailKit configuration loaded from the application's configuration sources.
/// </summary>
/// <remarks>
/// Named accounts inherit unspecified settings from the global configuration.
/// Every named account is validated after merging.
/// The global configuration is validated separately when used directly.
/// Settings are automatically reloaded when the underlying configuration changes.
/// </remarks>
public sealed class MailTidaConfiguration : IDisposable
{
    private static readonly Action<ILogger, string, Exception?> DebugMessage = LoggerMessage.Define<string>(LogLevel.Debug, new EventId(0, "ConfigurationDebug"), "{Message}");
    private const string DebugCategory = "TidaSystems.MailKit.Configuration";
    private readonly IConfiguration configuration;
    private readonly ILogger<MailTidaConfiguration> logger;
    private readonly IDisposable? reloadRegistration;
    private MailServiceSettings? current;
    private ExceptionDispatchInfo? loadError;

    /// <summary>
    /// Gets the current MailKit configuration, or null if no configuration is available.
    /// </summary>
    public MailServiceSettings? Current
    {
        get
        {
            Volatile.Read(ref loadError)?.Throw();
            return Volatile.Read(ref current);
        }
    }

    /// <summary>
    /// Initializes a new instance of the MailTidaConfiguration class.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="logger">An optional logger for configuration diagnostics.</param>
    public MailTidaConfiguration(IConfiguration configuration, ILogger<MailTidaConfiguration>? logger = null)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.logger = logger ?? NullLogger<MailTidaConfiguration>.Instance;
        LogDebug("Initializing MailKit configuration.");
        Reload(true);
        reloadRegistration = ChangeToken.OnChange(configuration.GetReloadToken, OnConfigurationChanged);
        LogDebug("MailKit configuration change listener registered successfully.");
    }

    private MailServiceSettings? Load()
    {
        IConfigurationSection section = configuration.GetSection("MailKit");
        if (!section.Exists())
        {
            return null;
        }
        MailServiceSettings settings = section.Get<MailServiceSettings>() ?? throw new InvalidConfigurationException("The 'MailKit' configuration section could not be bound to MailServiceSettings.");
        ResolveAccounts(settings);
        return settings;
    }

    private static void ResolveAccounts(MailServiceSettings settings)
    {
        if (settings.Accounts is null || settings.Accounts.Count == 0)
        {
            settings.Accounts = null;
            List<string> errorsdefault = [];
            _ = MergeAccount(settings, settings, "Default", errorsdefault);
            if (errorsdefault.Count > 0)
            {
                throw new InvalidConfigurationException(errorsdefault);
            }
            return;
        }
        List<string> errors = [];
        Dictionary<string, AccountSettings> resolved = new(settings.Accounts.Count);
        foreach (KeyValuePair<string, AccountSettings> account in settings.Accounts)
        {
            if (string.IsNullOrWhiteSpace(account.Key))
            {
                errors.Add("MailKit contains an account with an empty name.");
                continue;
            }
            if (account.Value is null)
            {
                errors.Add($"MailKit account '{account.Key}' has an invalid configuration.");
                continue;
            }
            resolved.Add(account.Key, MergeAccount(settings, account.Value, account.Key, errors));
        }
        if (errors.Count > 0)
        {
            throw new InvalidConfigurationException(errors);
        }
        settings.Accounts = resolved;
    }

    private static AccountSettings MergeAccount(AccountSettings global, AccountSettings overrides, string accountName, List<string> errors)
    {
        AccountSettings account = new()
        {
            Username = overrides.Username ?? global.Username,
            Password = overrides.Password ?? global.Password,
            OAuthToken = overrides.OAuthToken ?? global.OAuthToken,
            Alias = overrides.Alias ?? global.Alias,
            Name = overrides.Name ?? global.Name,
            AuthenticationMechanisms = overrides.AuthenticationMechanisms ?? global.AuthenticationMechanisms,
            ReplyTo = overrides.ReplyTo ?? global.ReplyTo,
            To = overrides.To ?? global.To,
            Cc = overrides.Cc ?? global.Cc,
            Bcc = overrides.Bcc ?? global.Bcc,
            Importance = overrides.Importance ?? global.Importance,
            Priority = overrides.Priority ?? global.Priority,
            XPriority = overrides.XPriority ?? global.XPriority,
            Timeout = overrides.Timeout ?? global.Timeout,
            LocalEndPoint = MergeLocalEndPoint(global.LocalEndPoint, overrides.LocalEndPoint, accountName, "LocalEndPoint", errors),
            CheckCertificateRevocation = overrides.CheckCertificateRevocation ?? global.CheckCertificateRevocation,
            SslProtocols = overrides.SslProtocols ?? global.SslProtocols,
            SslCipherSuitesPolicy = overrides.SslCipherSuitesPolicy ?? global.SslCipherSuitesPolicy,
            ClientCertificates = overrides.ClientCertificates ?? global.ClientCertificates,
            ProxyClient = MergeProxy(global.ProxyClient, overrides.ProxyClient, accountName, errors),
            ProtocolLogPath = overrides.ProtocolLogPath ?? global.ProtocolLogPath,
            Smtp = MergeSmtp(global.Smtp, overrides.Smtp, accountName, errors),
            Imap = MergeInbox(global.Imap, overrides.Imap, accountName, "IMAP", errors),
            Pop3 = MergeInbox(global.Pop3, overrides.Pop3, accountName, "POP3", errors)
        };
        ValidateAccount(account, accountName, errors);
        return account;
    }

    private static SmtpSettings? MergeSmtp(SmtpSettings? global, SmtpSettings? overrides, string accountName, List<string> errors)
    {
        if (global is null && overrides is null)
        {
            return null;
        }
        SmtpSettings settings = new()
        {
            Host = overrides?.Host ?? global?.Host,
            Port = overrides?.Port ?? global?.Port,
            SecureSocketOptions = overrides?.SecureSocketOptions ?? global?.SecureSocketOptions,
            LocalDomain = overrides?.LocalDomain ?? global?.LocalDomain,
            RequireTLS = overrides?.RequireTLS ?? global?.RequireTLS
        };
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            AddError(errors, accountName, "SMTP.Host", "is required.");
        }
        ValidatePort(settings.Port, accountName, "SMTP.Port", errors);
        if (settings.SecureSocketOptions.HasValue && !Enum.IsDefined(settings.SecureSocketOptions.Value))
        {
            AddError(errors, accountName, "SMTP.SecureSocketOptions", "contains an unsupported value.");
        }
        return settings;
    }

    private static InboxSettings? MergeInbox(InboxSettings? global, InboxSettings? overrides, string accountName, string protocol, List<string> errors)
    {
        if (global is null && overrides is null)
        {
            return null;
        }
        InboxSettings settings = new()
        {
            Host = overrides?.Host ?? global?.Host,
            Port = overrides?.Port ?? global?.Port,
            SecureSocketOptions = overrides?.SecureSocketOptions ?? global?.SecureSocketOptions
        };
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            AddError(errors, accountName, $"{protocol}.Host", "is required.");
        }
        ValidatePort(settings.Port, accountName, $"{protocol}.Port", errors);
        if (settings.SecureSocketOptions.HasValue && !Enum.IsDefined(settings.SecureSocketOptions.Value))
        {
            AddError(errors, accountName, $"{protocol}.SecureSocketOptions", "contains an unsupported value.");
        }
        return settings;
    }

    private static LocalEndPointSettings? MergeLocalEndPoint(LocalEndPointSettings? global, LocalEndPointSettings? overrides, string accountName, string property, List<string> errors)
    {
        if (global is null && overrides is null)
        {
            return null;
        }
        LocalEndPointSettings settings = new()
        {
            Address = overrides?.Address ?? global?.Address,
            Port = overrides?.Port ?? global?.Port
        };
        if (settings.Port.HasValue && (settings.Port.Value < 0 || settings.Port.Value > 65535))
        {
            AddError(errors, accountName, $"{property}.Port", "must be between 0 and 65535.");
        }
        if (string.IsNullOrWhiteSpace(settings.Address))
        {
            if (settings.Port.GetValueOrDefault() != 0)
            {
                AddError(errors, accountName, $"{property}.Address", "is required when a local port is specified.");
            }
        }
        else if (!IPAddress.TryParse(settings.Address, out _))
        {
            AddError(errors, accountName, $"{property}.Address", "must be a valid IP address.");
        }
        return settings;
    }

    private static ProxyClientSettings? MergeProxy(ProxyClientSettings? global, ProxyClientSettings? overrides, string accountName, List<string> errors)
    {
        if (global is null && overrides is null)
        {
            return null;
        }
        ProxyClientSettings settings = new()
        {
            Type = overrides?.Type ?? global?.Type,
            ProxyHost = overrides?.ProxyHost ?? global?.ProxyHost,
            ProxyPort = overrides?.ProxyPort ?? global?.ProxyPort,
            ProxyCredentials = MergeProxyCredentials(global?.ProxyCredentials, overrides?.ProxyCredentials, accountName, errors),
            LocalEndPoint = MergeLocalEndPoint(global?.LocalEndPoint, overrides?.LocalEndPoint, accountName, "ProxyClient.LocalEndPoint", errors),
            CheckCertificateRevocation = overrides?.CheckCertificateRevocation ?? global?.CheckCertificateRevocation,
            SslProtocols = overrides?.SslProtocols ?? global?.SslProtocols,
            ClientCertificates = overrides?.ClientCertificates ?? global?.ClientCertificates
        };
        if (string.IsNullOrWhiteSpace(settings.Type))
        {
            AddError(errors, accountName, "ProxyClient.Type", "is required.");
        }
        else if (settings.Type == "SystemProxy")
        {
            if (settings.LocalEndPoint is not null && (!string.IsNullOrWhiteSpace(settings.LocalEndPoint.Address) || settings.LocalEndPoint.Port.GetValueOrDefault() != 0))
            {
                AddError(errors, accountName, "ProxyClient.LocalEndPoint", "cannot be configured with SystemProxy.");
            }
            if (settings.CheckCertificateRevocation.HasValue || settings.SslProtocols.HasValue || settings.ClientCertificates is { Length: > 0 })
            {
                AddError(errors, accountName, "ProxyClient", "TLS settings require HttpsProxyClient.");
            }
            if (settings.ProxyCredentials is not null)
            {
                AddError(errors, accountName, "ProxyClient.ProxyCredentials", "cannot be configured with SystemProxy.");
            }
            if (!string.IsNullOrWhiteSpace(settings.ProxyHost) || settings.ProxyPort.HasValue)
            {
                AddError(errors, accountName, "ProxyClient", "ProxyHost and ProxyPort cannot be configured with SystemProxy.");
            }
        }
        else if (settings.Type is "Socks4Client" or "Socks4aClient" or "Socks5Client" or "HttpProxyClient" or "HttpsProxyClient")
        {
            if (string.IsNullOrWhiteSpace(settings.ProxyHost))
            {
                AddError(errors, accountName, "ProxyClient.ProxyHost", "is required.");
            }
            if (!settings.ProxyPort.HasValue || settings.ProxyPort.Value < 1 || settings.ProxyPort.Value > 65535)
            {
                AddError(errors, accountName, "ProxyClient.ProxyPort", "must be between 1 and 65535.");
            }
            if (settings.Type != "HttpsProxyClient" && (settings.CheckCertificateRevocation.HasValue || settings.SslProtocols.HasValue || settings.ClientCertificates is { Length: > 0 }))
            {
                AddError(errors, accountName, "ProxyClient", "TLS settings require HttpsProxyClient.");
            }
            if (settings.Type == "HttpsProxyClient")
            {
                ValidateCertificates(settings.ClientCertificates, accountName, "ProxyClient.ClientCertificates", errors);
            }
        }
        else
        {
            AddError(errors, accountName, "ProxyClient.Type", $"'{settings.Type}' is not a supported proxy client type.");
        }
        return settings;
    }

    private static ProxyCredentialsSettings? MergeProxyCredentials(ProxyCredentialsSettings? global, ProxyCredentialsSettings? overrides, string accountName, List<string> errors)
    {
        if (global is null && overrides is null)
        {
            return null;
        }
        ProxyCredentialsSettings settings = new()
        {
            UserName = overrides?.UserName ?? global?.UserName,
            Password = overrides?.Password ?? global?.Password,
            Domain = overrides?.Domain ?? global?.Domain
        };
        if (string.IsNullOrWhiteSpace(settings.UserName))
        {
            AddError(errors, accountName, "ProxyClient.ProxyCredentials.UserName", "is required.");
        }
        if (string.IsNullOrWhiteSpace(settings.Password))
        {
            AddError(errors, accountName, "ProxyClient.ProxyCredentials.Password", "is required.");
        }
        return settings;
    }

    private static void ValidateAccount(AccountSettings settings, string accountName, List<string> errors)
    {
        bool hasUsername = !string.IsNullOrWhiteSpace(settings.Username);
        bool hasPassword = !string.IsNullOrWhiteSpace(settings.Password);
        bool hasOAuthToken = !string.IsNullOrWhiteSpace(settings.OAuthToken);
        if (hasUsername && !hasPassword && !hasOAuthToken)
        {
            AddError(errors, accountName, "Authentication", "Password or OAuthToken is required when Username is specified.");
        }
        if (!hasUsername && (hasPassword || hasOAuthToken))
        {
            AddError(errors, accountName, "Authentication", "Username is required when Password or OAuthToken is specified.");
        }
        if (settings.AuthenticationMechanisms is not null)
        {
            for (int i = 0; i < settings.AuthenticationMechanisms.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(settings.AuthenticationMechanisms[i]))
                {
                    AddError(errors, accountName, $"AuthenticationMechanisms[{i}]", "cannot be empty.");
                }
            }
            if (hasUsername && settings.AuthenticationMechanisms.Length == 0)
            {
                AddError(errors, accountName, "AuthenticationMechanisms", "cannot be empty when authentication is configured.");
            }
            if (hasOAuthToken && settings.AuthenticationMechanisms.Length > 0 && !settings.AuthenticationMechanisms.Contains("OAUTHBEARER", StringComparer.OrdinalIgnoreCase) && !settings.AuthenticationMechanisms.Contains("XOAUTH2", StringComparer.OrdinalIgnoreCase))
            {
                AddError(errors, accountName, "AuthenticationMechanisms", "must allow OAUTHBEARER or XOAUTH2 when OAuthToken is configured.");
            }
        }
        ValidateCertificates(settings.ClientCertificates, accountName, "ClientCertificates", errors);
        ValidateCipherSuites(settings.SslCipherSuitesPolicy, accountName, "SslCipherSuitesPolicy", errors);
        ValidateMailbox(settings.Alias, accountName, "Alias", errors);
        ValidateMailboxes(settings.ReplyTo, accountName, "ReplyTo", errors);
        ValidateMailboxes(settings.To, accountName, "To", errors);
        ValidateMailboxes(settings.Cc, accountName, "Cc", errors);
        ValidateMailboxes(settings.Bcc, accountName, "Bcc", errors);
        ValidateProtocolLogPath(settings.ProtocolLogPath, accountName, errors);
        if (settings.Importance.HasValue && !Enum.IsDefined(settings.Importance.Value))
        {
            AddError(errors, accountName, "Importance", "contains an unsupported value.");
        }
        if (settings.Priority.HasValue && !Enum.IsDefined(settings.Priority.Value))
        {
            AddError(errors, accountName, "Priority", "contains an unsupported value.");
        }
        if (settings.XPriority.HasValue && !Enum.IsDefined(settings.XPriority.Value))
        {
            AddError(errors, accountName, "XPriority", "contains an unsupported value.");
        }
        if (settings.Timeout.HasValue && settings.Timeout.Value != Timeout.Infinite && settings.Timeout.Value <= 0)
        {
            AddError(errors, accountName, "Timeout", "must be greater than zero or -1 (infinite).");
        }
    }

    private static void ValidateCertificates(CertificateFileSettings[]? certificates, string accountName, string property, List<string> errors)
    {
        if (certificates is null)
        {
            return;
        }
        for (int i = 0; i < certificates.Length; i++)
        {
            CertificateFileSettings? item = certificates[i];
            string itemProperty = $"{property}[{i}]";
            if (item is null || string.IsNullOrWhiteSpace(item.Path))
            {
                AddError(errors, accountName, itemProperty, "certificate Path is required.");
                continue;
            }
            if (!File.Exists(item.Path))
            {
                AddError(errors, accountName, itemProperty, $"certificate file '{item.Path}' does not exist.");
                continue;
            }
            try
            {
#if NET8_0
                using X509Certificate2 certificate = new(item.Path, item.Password, X509KeyStorageFlags.EphemeralKeySet);
#else
                using X509Certificate2 certificate = X509CertificateLoader.LoadPkcs12FromFile(item.Path, item.Password, X509KeyStorageFlags.EphemeralKeySet);
#endif
                if (!certificate.HasPrivateKey)
                {
                    AddError(errors, accountName, itemProperty, "certificate must contain a private key.");
                }
            }
            catch (Exception exception)
            {
                AddError(errors, accountName, itemProperty, $"certificate cannot be loaded: {exception.Message}");
            }
        }
    }

    private static void ValidateCipherSuites(TlsCipherSuite[]? suites, string accountName, string property, List<string> errors)
    {
        if (suites is not { Length: > 0 })
        {
            return;
        }
        if (OperatingSystem.IsWindows() || OperatingSystem.IsAndroid())
        {
            AddError(errors, accountName, property, "is not supported on Windows or Android.");
            return;
        }
        try
        {
            _ = new CipherSuitesPolicy(suites);
        }
        catch (Exception exception)
        {
            AddError(errors, accountName, property, $"cannot be applied: {exception.Message}");
        }
    }

    private static void ValidateMailbox(string? address, string accountName, string property, List<string> errors)
    {
        if (!string.IsNullOrWhiteSpace(address) && !MailboxAddress.TryParse(address, out _))
        {
            AddError(errors, accountName, property, $"'{address}' is not a valid mailbox address.");
        }
    }

    private static void ValidateMailboxes(string[]? addresses, string accountName, string property, List<string> errors)
    {
        if (addresses is null)
        {
            return;
        }
        for (int i = 0; i < addresses.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(addresses[i]) || !MailboxAddress.TryParse(addresses[i], out _))
            {
                AddError(errors, accountName, $"{property}[{i}]", "must contain a valid mailbox address.");
            }
        }
    }

    private static void ValidatePort(int? port, string accountName, string property, List<string> errors)
    {
        if (port.HasValue && (port.Value < 0 || port.Value > 65535))
        {
            AddError(errors, accountName, property, "must be between 0 and 65535.");
        }
    }

    private static void ValidateProtocolLogPath(string? path, string accountName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }
        try
        {
            using FileStream stream = File.Open(path, FileMode.Append, FileAccess.Write, FileShare.Read);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            AddError(errors, accountName, "ProtocolLogPath", $"cannot be opened: {exception.Message}");
        }
    }

    private static void AddError(List<string> errors, string accountName, string property, string message)
    {
        errors.Add($"MailKit account '{accountName}': {property} {message}");
    }

    private void OnConfigurationChanged()
    {
        LogDebug("MailKit configuration change detected. Reloading settings.");
        Reload(false);
    }

    private void Reload(bool initialLoad)
    {
        try
        {
            MailServiceSettings? settings = Load();
            Volatile.Write(ref current, settings);
            Volatile.Write(ref loadError, null);
            LogDebug(settings is null ? "MailKit configuration section not found. No mail protocols are configured." : initialLoad ? "MailKit configuration initialized successfully." : "MailKit configuration reloaded successfully.");
        }
        catch (Exception exception)
        {
            Volatile.Write(ref loadError, ExceptionDispatchInfo.Capture(exception));
            Volatile.Write(ref current, null);
            LogError(exception, initialLoad ? "Invalid initial MailKit configuration." : "Invalid MailKit configuration reload.");
            if (initialLoad)
            {
                throw;
            }
        }
    }

    private void LogDebug(string message)
    {
        DebugMessage(logger, message, null);
        if (Debugger.IsAttached)
        {
            Debugger.Log(0, DebugCategory, $"[{DebugCategory}] {message}{Environment.NewLine}");
        }
    }

    private void LogError(Exception exception, string message)
    {
        logger.LogError(exception, "{Message}", message);
        if (Debugger.IsAttached)
        {
            Debugger.Log(0, DebugCategory, $"[{DebugCategory}] ERROR: {message}{Environment.NewLine}{exception}{Environment.NewLine}");
        }
    }

    /// <summary>
    /// Releases the configuration change subscription.
    /// </summary>
    public void Dispose()
    {
        reloadRegistration?.Dispose();
    }
}
