
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MailKit.Net.Pop3;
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

await using Pop3Client client = await mailFactory.CreatePop3ClientAsync();

Console.WriteLine($"Connected to POP3.");
Console.WriteLine($"Messages: {client.Count}");
Console.WriteLine();

for (int index = 0; index < client.Count; index++)
{
    MimeMessage message = await client.GetMessageAsync(index);
    Console.WriteLine($"From: {message.From}");
    Console.WriteLine($"Subject: {message.Subject}");
    Console.WriteLine($"Date: {message.Date}");
    Console.WriteLine(new string('-', 60));
}

await client.DisconnectAsync(true);

Console.WriteLine("POP3 session completed.");
