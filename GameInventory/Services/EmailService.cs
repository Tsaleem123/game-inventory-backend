
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Options;
namespace GameInventory.Services;
public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly IHostEnvironment _env;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> emailSettings, IHostEnvironment env, ILogger<EmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _env = env;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null)
    {
        // Local development without an SMTP account: print the email (and the
        // confirmation / reset link inside it) to the terminal instead of sending
        // it, so new contributors can sign up without setting up Gmail first.
        // Only in Development, and only when the sender account isn't configured.
        if (_env.IsDevelopment() &&
            (string.IsNullOrWhiteSpace(_emailSettings.SenderEmail) || string.IsNullOrWhiteSpace(_emailSettings.Password)))
        {
            _logger.LogWarning(
                "Email not sent (EmailSettings__SenderEmail/Password are empty in .env). Here it is instead:\n" +
                "  To:      {To}\n  Subject: {Subject}\n\n{Body}\n",
                to, subject, body);
            return;
        }

        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
        msg.To.Add(MailboxAddress.Parse(to));
        msg.Subject = subject;
        msg.Body = new BodyBuilder { TextBody = body, HtmlBody = htmlBody }.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.SmtpPort, false);
        await smtp.AuthenticateAsync(_emailSettings.SenderEmail, _emailSettings.Password);
        await smtp.SendAsync(msg);
        await smtp.DisconnectAsync(true);
    }
}
