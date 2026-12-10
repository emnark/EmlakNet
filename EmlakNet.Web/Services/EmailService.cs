using System.Net;
using System.Net.Mail;

namespace EmlakNet.Web.Services;


public interface IEmailService
{
    bool IsConfigured { get; }
    Task SendEmailAsync(string toEmail, string subject, string htmlBody);
}

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;

    public SmtpEmailService(IConfiguration config)
    {
        _config = config;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["EmailSettings:SenderEmail"]) &&
        !string.IsNullOrWhiteSpace(_config["EmailSettings:SenderPassword"]);

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        var host = _config["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
        var port = int.Parse(_config["EmailSettings:SmtpPort"] ?? "587");
        var senderEmail = _config["EmailSettings:SenderEmail"]!;
        var senderPassword = _config["EmailSettings:SenderPassword"]!;
        var senderName = _config["EmailSettings:SenderName"] ?? "EmlakNet";

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(senderEmail, senderPassword),
            EnableSsl = true
        };

        using var mail = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        mail.To.Add(toEmail);

        await client.SendMailAsync(mail);
    }
}
