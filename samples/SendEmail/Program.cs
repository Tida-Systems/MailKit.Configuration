
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

string account = args.Length > 0 ? args[0] : "Info";
if (account != "Info" && account != "Support")
{
    throw new ArgumentException("Choose a configured account: Info or Support.");
}

MimeMessage message = mailFactory.CreateMessage(account);
message.Subject = $"MailKit SMTP example: {account}";
message.Body = new BodyBuilder
{
    TextBody = "Questa è la versione testuale del messaggio.",
    HtmlBody = "<html><body><h1>Ciao!</h1><p>Questa è la versione <strong>HTML</strong> del messaggio.</p></body></html>"
}.ToMessageBody();

await using SmtpClient client = await mailFactory.CreateSmtpClientAsync(account);
await client.SendAsync(message);
await client.DisconnectAsync(true);

Console.WriteLine($"Message sent using account {account} to {message.To}.");
