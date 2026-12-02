# .NET 10 Samples

These sample applications demonstrate how to use **TidaSystems.MailKit.Configuration** with SMTP, POP3, and IMAP.

The library supports **.NET 8 through .NET 11**, while these sample applications target **.NET 10**.

All samples use the library's public factories, reference the library directly through `ProjectReference`, and are configured for Native AOT publishing.

## Available Samples

| Sample                         | Description                                                                  |
| ------------------------------ | ---------------------------------------------------------------------------- |
| [SendEmail](SendEmail)         | Send an email as `Info` or `Support` with per-profile SMTP credentials and connection overrides. |
| [ReadPop3](ReadPop3)           | Retrieve the latest 10 messages from a POP3 mailbox.                         |
| [ReadImapInbox](ReadImapInbox) | Read the latest 10 messages from an IMAP Inbox in read-only mode.            |

## Configuration

Each sample includes an `appsettings.json` containing example server settings.

Update the server hostnames and other non-sensitive settings for your email provider.

**Do not store passwords or access tokens in the repository.** Use environment variables instead:

```powershell
$env:MailKit__Username = "user@example.com"
$env:MailKit__Password = "your-app-password"
```

For OAuth 2.0 authentication, set `MailKit__OAuthToken` instead of the password.

Environment variables override values from `appsettings.json` when using the standard .NET configuration providers in the samples.

The SMTP example defines `Info` and `Support` profiles in `SendEmail/appsettings.json`. It uses `Info` by default, or accepts the profile name as its first command-line argument:

```powershell
dotnet run --project samples/SendEmail -- Info
dotnet run --project samples/SendEmail -- Support
```

The sample passes the selected profile to **both** `MimeMessageFactory.CreateMessage(profile)` and `SmtpClientFactory.CreateSmtpClientAsync(profile)`.

Set per-profile credentials without saving them in `appsettings.json`:

```powershell
$env:MailKit__Username = "default@example.com"
$env:MailKit__Password = "DEFAULT_APP_PASSWORD"
$env:MailKit__Senders__Support__From__Username = "support@example.com"
$env:MailKit__Senders__Support__From__Password = "SUPPORT_APP_PASSWORD"
```

For local development with User Secrets, run:

```powershell
dotnet user-secrets init --project samples/SendEmail
dotnet user-secrets set "MailKit:Senders:Support:From:Username" "support@example.com" --project samples/SendEmail
dotnet user-secrets set "MailKit:Senders:Support:From:Password" "SUPPORT_APP_PASSWORD" --project samples/SendEmail
$env:DOTNET_ENVIRONMENT = "Development"
```

You can also override the sender's SMTP server with `MailKit__Senders__Support__From__Smtp__Host`, `__Port`, and `__SecureSocketOptions`. Omitted sender SMTP properties inherit the global `MailKit:Smtp` values. User Secrets are for development only; never commit live passwords to Git. See the [main README](../README.md#credentials-environment-variables-and-net-user-secrets) for details.

## Running the Samples

From the repository root, run the example you need:

```powershell
dotnet run --project samples/SendEmail
dotnet run --project samples/ReadPop3
dotnet run --project samples/ReadImapInbox
```

The **SendEmail** sample uses `MimeMessageFactory` to initialize a message from the `Info` sender profile and MimeKit's `BodyBuilder` to create HTML and plain-text content.

The **ReadPop3** and **ReadImapInbox** samples retrieve up to 10 messages. IMAP opens the Inbox in read-only mode.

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

Developed by [TidaSystems](https://tida.website).