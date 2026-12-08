using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace Infrastructure;

public class Email(IConfiguration config, ILogger<Email> logger) : IEmail
{
    public async Task<bool> Send(string address, string subject, string body)
    {
        var host = config["Smtp:Host"];
        var from = config["Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from)) return false;
        try
        {
            using var client = new SmtpClient(host, int.TryParse(config["Smtp:Port"], out var port) ? port : 587);
            client.EnableSsl = true;
            client.Credentials = new NetworkCredential(config["Smtp:User"], config["Smtp:Password"]);
            using var message = new MailMessage(from, address, subject, body);
            await client.SendMailAsync(message);
            return true;
        }
        catch
        {
            logger.LogWarning("No fue posible enviar una notificacion por correo.");
            return false;
        }
    }
}