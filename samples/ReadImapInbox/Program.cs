
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MailKit;
using MailKit.Net.Imap;
using MimeKit;
using TidaSystems.MailKit.Configuration;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Services.AddMailKitTida();

using IHost host = builder.Build();
MailTidaFactory mailFactory = host.Services.GetRequiredService<MailTidaFactory>();

await using ImapClient client = await mailFactory.CreateImapClientAsync();
IMailFolder inbox = client.Inbox;
await inbox.OpenAsync(FolderAccess.ReadOnly);

Console.WriteLine("Connected to IMAP.");
Console.WriteLine($"Messages: {inbox.Count}");
Console.WriteLine();

for (int index = 0; index < inbox.Count; index++)
{
    MimeMessage message = await inbox.GetMessageAsync(index);
    Console.WriteLine($"From: {message.From}");
    Console.WriteLine($"Subject: {message.Subject}");
    Console.WriteLine($"Date: {message.Date}");
    Console.WriteLine(new string('-', 60));
}

await client.DisconnectAsync(true);

Console.WriteLine("IMAP session completed.");
