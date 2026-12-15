# TidaSystems.MailKit.Configuration

Configuration-driven factories for [MailKit](https://github.com/jstedfast/MailKit) SMTP, POP3, and IMAP clients, supporting .NET 8 through .NET 11.

Simplify email integration using standard .NET configuration and dependency injection. Create connected and authenticated MailKit clients, manage named accounts with inherited configuration, and build MIME messages without repeating connection and configuration code.

**Full documentation:** [TidaSystems MailKit.Configuration Documentation](https://tida.website/documentation/mailkit-configuration)

Developed and maintained by [TidaSystems](https://tida.website).

## Features

- SMTP, POP3, and IMAP client factories
- Username/password and OAuth 2.0 authentication
- Named accounts with optional configuration overrides
- Shared default configuration with per-account overrides
- TLS, client certificates, proxies, and protocol logging
- Automatic configuration reload
- Built-in dependency injection support
- Native AOT support

## Requirements

- .NET 8 or later
- An SMTP, POP3, or IMAP server, depending on the protocols used

## Dependencies

MailKit is the underlying library used for SMTP, POP3, IMAP, and MIME message handling.

For information about using MailKit clients and their features, refer to the official [MailKit documentation](https://github.com/jstedfast/MailKit).

## Installation

```bash
dotnet add package TidaSystems.MailKit.Configuration
```

## Registration

Register the services in `Program.cs`:

```csharp
using TidaSystems.MailKit.Configuration;

builder.Services.AddMailKitTida();
```

This registers:

- `MailTidaConfiguration`
- `MailTidaFactory`

Both services are registered as singletons.

`MailTidaFactory` provides methods for creating SMTP, POP3, and IMAP clients, as well as MIME messages.

Each client factory creates a new connected client and authenticates it when credentials are configured. The caller is responsible for disposing the client.

## Configuration

Add a `MailKit` section to `appsettings.json`.

**The entire configuration is optional**, including the global default settings and the `Accounts` section.

You can use the library with only the global configuration, without defining any named accounts.

All configuration properties are optional overrides, not mandatory declarations. However, when a protocol is configured or used, all settings required for that operation must be provided either globally or by the selected account.

### Default configuration

All factory methods accept an optional account name.

When no account name is supplied, the global `MailKit` configuration is used.

For example:

```csharp
MimeMessage message = mailFactory.CreateMessage();

await using SmtpClient client = await mailFactory.CreateSmtpClientAsync(ct: ct);
```

Both operations use the global default configuration.

This behavior remains unchanged even when named accounts are defined. Omitting the account name always selects the global configuration.

### Named accounts are optional

The `Accounts` section is completely optional.

You can start with a single global configuration and introduce named accounts whenever needed.

Named accounts inherit the global configuration and can override individual properties.

When an account property is specified, it replaces the corresponding global value. When omitted, the account inherits the global value.

The same rule applies to nested settings, including SMTP, IMAP, POP3, proxy, and other configuration objects.

If a property is not specified either globally or in the named account, it remains unconfigured.

You only need to configure the protocols and settings your application actually uses.

### Example

```json
{
  "MailKit": {
    "Username": "default@example.com",
    "Password": "DEFAULT_APP_PASSWORD",
    "Timeout": 30000,
    "CheckCertificateRevocation": true,
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "SecureSocketOptions": "StartTls"
    },
    "Accounts": {
      "Info": {},
      "Support": {},
      "Billing": {
        "Alias": "billing@example.com",
        "Name": "Billing Department"
      }
    }
  }
}
```

In this example:

- `Info` inherits all global settings.
- `Support` inherits all global settings.
- `Billing` inherits all global settings but overrides the sender identity.

An empty account such as `"Info": {}` is completely valid. It inherits all global settings without overriding anything.

### Separate application logic from email organization

One of the main advantages of named accounts is that your application code does not need to know how your email infrastructure is organized.

You can define named accounts from the beginning, even if they initially use exactly the same configuration.

For example:

```json
{
  "MailKit": {
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "SecureSocketOptions": "StartTls"
    },
    "Username": "default@example.com",
    "Password": "DEFAULT_PASSWORD",
    "Accounts": {
      "Info": {},
      "Support": {},
      "Billing": {}
    }
  }
}
```

Your application can already use these accounts:

```csharp
MimeMessage message = mailFactory.CreateMessage("Support");
await using SmtpClient client = await mailFactory.CreateSmtpClientAsync("Support", ct);
```

Initially, all accounts use the same SMTP server and credentials.

Later, if your organization decides to use separate email addresses, mailboxes, credentials, or SMTP servers, simply update the configuration:

```json
{
  "MailKit": {
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "SecureSocketOptions": "StartTls"
    },
    "Username": "default@example.com",
    "Password": "DEFAULT_PASSWORD",
    "Accounts": {
      "Info": {
        "Alias": "info@example.com"
      },
      "Support": {
        "Alias": "support@example.com",
        "Username": "support@example.com",
        "Password": "SUPPORT_PASSWORD",
        "Smtp": {
          "Host": "smtp-support.example.com"
        }
      },
      "Billing": {
        "Alias": "billing@example.com",
        "Username": "billing@example.com",
        "Password": "BILLING_PASSWORD",
        "Smtp": {
          "Host": "smtp-billing.example.com"
        }
      }
    }
  }
}
```

**No application code changes are required.**

The application continues using the same account names. The configuration determines which email addresses, credentials, and servers are used.

This makes it possible to start with a single shared mailbox and progressively split email responsibilities across multiple accounts without modifying or redeploying application code.

### Global configuration without named accounts

The global configuration can also be used directly, without defining any named accounts or an `Accounts` section.

```json
{
  "MailKit": {
    "Username": "user@example.com",
    "Password": "APP_PASSWORD",
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "SecureSocketOptions": "StartTls"
    }
  }
}
```

If no named accounts are configured, the global configuration is validated during application startup.

When named accounts exist, each account is validated after merging its settings with the global defaults. The global configuration itself is not required to be independently valid.

If the global configuration is used directly, missing or incomplete settings are reported when the corresponding operation is requested.

### Credentials and secrets

Do not commit passwords or access tokens to `appsettings.json` or source control.

Use environment variables, .NET User Secrets, or your deployment's secret manager.

For example, in PowerShell:

```powershell
$env:MailKit__Username = "default@example.com"
$env:MailKit__Password = "DEFAULT_APP_PASSWORD"

$env:MailKit__Accounts__Support__Username = "support@example.com"
$env:MailKit__Accounts__Support__Password = "SUPPORT_APP_PASSWORD"
```

The standard .NET configuration providers map `__` in environment variable names to `:` in configuration paths.

For .NET User Secrets:

```powershell
dotnet user-secrets init
dotnet user-secrets set "MailKit:Username" "default@example.com"
dotnet user-secrets set "MailKit:Password" "DEFAULT_APP_PASSWORD"
dotnet user-secrets set "MailKit:Accounts:Support:Username" "support@example.com"
dotnet user-secrets set "MailKit:Accounts:Support:Password" "SUPPORT_APP_PASSWORD"
```

User Secrets are intended for local development and are not encrypted. For production, use environment variables or a secure secret manager.

### OAuth 2.0 authentication

OAuth 2.0 is supported through `OAuthToken` and `Username`.

```json
{
  "MailKit": {
    "Username": "user@example.com",
    "OAuthToken": "ACCESS_TOKEN",
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "SecureSocketOptions": "StartTls"
    }
  }
}
```

The factory uses `OAUTHBEARER` or `XOAUTH2`, depending on the mechanisms supported by the server.

OAuth tokens can also be overridden by individual accounts.

## Sending email

Inject `MailTidaFactory` into your service:

```csharp
using MailKit.Net.Smtp;
using MimeKit;
using TidaSystems.MailKit.Configuration;

public class EmailService(MailTidaFactory mailFactory)
{
    public async Task SendAsync(CancellationToken ct)
    {
        MimeMessage message = mailFactory.CreateMessage("Info");
        message.To.Add(MailboxAddress.Parse("recipient@example.com"));
        message.Subject = "Hello!";

        BodyBuilder body = new()
        {
            TextBody = "Hello from TidaSystems!",
            HtmlBody = "<h1>Hello!</h1><p>Welcome to TidaSystems.</p>"
        };

        message.Body = body.ToMessageBody();

        await using SmtpClient client = await mailFactory.CreateSmtpClientAsync("Info", ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
```

The account name passed to `CreateMessage` and `CreateSmtpClientAsync` selects the same named account.

If no account name is supplied, the global configuration is used.

### Message defaults

`CreateMessage()` applies the configured message defaults:

- `Alias` and `Name` for the sender identity
- `ReplyTo`
- `To`
- `Cc`
- `Bcc`
- `Importance`
- `Priority`
- `XPriority`

`Alias` is optional. When configured, it is used as the sender email address. `

# Changelog

## [5.1.0]

### Fixed

- `MailTidaFactory.CreateMessage()` now uses the account username
  as the sender address when no alias is configured and the
  username can be parsed as a mailbox address with a domain.
- An explicitly configured alias continues to take precedence.
  If neither an alias nor a suitable username is available,
  the sender remains unset for the caller to supply.
- Updated MailKit from 5.0.0 to 5.1.0.

The public API, configuration schema, and authentication
behavior remain unchanged.

## [5.0.0]

### Added

- Initial public release with SMTP, POP3, and IMAP client
  factories, named accounts with inherited configuration,
  automatic configuration reload, and Native AOT support.