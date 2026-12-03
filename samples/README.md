# .NET 10 Samples

These sample applications demonstrate how to use **TidaSystems.MailKit.Configuration** with SMTP, POP3, and IMAP.

The library supports **.NET 8 through .NET 11**, while these sample applications target **.NET 10**.

All samples use the library's public `MailTidaFactory`, reference the library directly through `ProjectReference`, and are configured for Native AOT publishing.

## Available Samples

| Sample                         | Description                                                                                                    |
| ------------------------------ | -------------------------------------------------------------------------------------------------------------- |
| [SendEmail](SendEmail)         | Send emails using named accounts (`Info` or `Support`) with inherited configuration and per-account overrides. |
| [ReadPop3](ReadPop3)           | Connect to a POP3 mailbox and retrieve its messages.                                                           |
| [ReadImapInbox](ReadImapInbox) | Connect to an IMAP mailbox and read messages from the Inbox in read-only mode.                                 |

## Configuration

Each sample includes an `appsettings.json` containing example server settings.

Update the server hostnames and other non-sensitive settings for your email provider.

**Do not store passwords or access tokens in the repository.** Use environment variables instead:

```powershell
$env:MailKit__Username = "user@example.com"
$env:MailKit__Password = "your-app-password"
```

For OAuth 2.0 authentication, set `MailKit__OAuthToken` instead of the password.

Environment variables override values from `appsettings.json` when using the standard .NET configuration providers.

### SendEmail

The SMTP example defines two named accounts, `Info` and `Support`, in `SendEmail/appsettings.json`.

It uses `Info` by default, or accepts the account name as its first command-line argument:

```powershell
dotnet run --project samples/SendEmail
dotnet run --project samples/SendEmail -- Info
dotnet run --project samples/SendEmail -- Support
```

The selected account is passed to both `MailTidaFactory.CreateMessage(account)` and `MailTidaFactory.CreateSmtpClientAsync(account)`.

Set account-specific credentials without saving them in `appsettings.json`:

```powershell
$env:MailKit__Username = "default@example.com"
$env:MailKit__Password = "DEFAULT_APP_PASSWORD"
$env:MailKit__Accounts__Support__Username = "support@example.com"
$env:MailKit__Accounts__Support__Password = "SUPPORT_APP_PASSWORD"
```

You can also override the SMTP server for Support:

```powershell
$env:MailKit__Accounts__Support__Smtp__Host = "smtp-support.example.com"
$env:MailKit__Accounts__Support__Smtp__Port = "465"
$env:MailKit__Accounts__Support__Smtp__SecureSocketOptions = "SslOnConnect"
```

Unspecified account properties inherit their corresponding global values.

### ReadPop3 and ReadImapInbox

Both examples use the global default configuration without defining named accounts.

Set the appropriate server settings in their respective `appsettings.json` files:

- `ReadPop3/appsettings.json`: `MailKit:Pop3`
- `ReadImapInbox/appsettings.json`: `MailKit:Imap`

Global credentials can be supplied using the same environment variables shown above.

## Running the Samples

From the repository root, run the example you need:

```powershell
dotnet run --project samples/SendEmail
dotnet run --project samples/ReadPop3
dotnet run --project samples/ReadImapInbox
```

The **SendEmail** sample uses `MailTidaFactory` to create a MIME message and an SMTP client. MimeKit's `BodyBuilder` is used to create HTML and plain-text content.

The **ReadPop3** sample connects to a POP3 mailbox and retrieves its messages.

The **ReadImapInbox** sample connects to an IMAP mailbox and retrieves messages from the Inbox in read-only mode.

## Build and Native AOT

Build the solution:

```powershell
dotnet build TidaSystems.MailKit.Configuration.slnx -c Release
```

To publish individual samples with Native AOT:

```powershell
dotnet publish samples/SendEmail -c Release -r win-x64
dotnet publish samples/ReadPop3 -c Release -r win-x64
dotnet publish samples/ReadImapInbox -c Release -r win-x64
```

Replace `win-x64` with the runtime identifier appropriate for your target platform.

## Documentation

For installation instructions, configuration options, and general usage, see the [main README](../README.md).

For complete configuration references, advanced examples, and troubleshooting, visit the [TidaSystems MailKit.Configuration documentation](https://tida.website/documentation/mailkit-configuration).

For information about SMTP, POP3, IMAP, and MIME message handling, see the official [MailKit documentation](https://github.com/jstedfast/MailKit).

Developed by [TidaSystems](https://tida.website).