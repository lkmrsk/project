using AnimeShop.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AnimeShop.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;

    public SmtpEmailSender(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendPasswordResetEmailAsync(
        string email,
        string resetLink)
    {
        var host = _configuration["Smtp:Host"]
            ?? throw new InvalidOperationException(
                "SMTP Host не настроен.");

        var username = _configuration["Smtp:Username"]
            ?? throw new InvalidOperationException(
                "SMTP Username не настроен.");

        var password = _configuration["Smtp:Password"]
            ?? throw new InvalidOperationException(
                "SMTP Password не настроен.");

        var from = _configuration["Smtp:From"]
            ?? username;

        int port = int.Parse(
            _configuration["Smtp:Port"] ?? "587");

        var message = new MimeMessage();

        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(email));

        message.Subject = "AnimeShop — сброс пароля";

        message.Body = new TextPart("plain")
        {
            Text =
                "Вы запросили сброс пароля AnimeShop.\n\n" +
                "Перейдите по ссылке:\n" +
                resetLink + "\n\n" +
                "Ссылка действует 30 минут.\n\n" +
                "Если вы не запрашивали сброс, " +
                "просто проигнорируйте письмо."
        };

        using var smtp = new SmtpClient();

        await smtp.ConnectAsync(
            host,
            port,
            SecureSocketOptions.StartTls);

        await smtp.AuthenticateAsync(
            username,
            password);

        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }
}
