using System.Net;
using System.Net.Mail;
using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration          _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var host     = _config["Smtp:Host"]     ?? throw new InvalidOperationException("Smtp:Host not configured");
        var port     = int.Parse(_config["Smtp:Port"]  ?? "587");
        var username = _config["Smtp:Username"] ?? "";
        var password = _config["Smtp:Password"] ?? "";
        var from     = _config["Smtp:From"]     ?? username;
        var enableSsl = bool.Parse(_config["Smtp:EnableSsl"] ?? "true");

        using var message = new MailMessage(from, to, subject, htmlBody) { IsBodyHtml = true };
        using var client  = new SmtpClient(host, port)
        {
            UseDefaultCredentials = false,
            Credentials           = new NetworkCredential(username, password),
            EnableSsl             = enableSsl,
        };

        try
        {
            await client.SendMailAsync(message);
            _logger.LogInformation("Email sent to {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send email to {To}", to);
            throw;
        }
    }
}
