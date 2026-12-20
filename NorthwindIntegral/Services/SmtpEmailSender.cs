using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using MimeKit;

namespace NorthwindIntegral.Services;

public sealed class SmtpEmailSender(IOptions<EmailOptions> options, IHostEnvironment environment) : IEmailSender
{
    public Task SendEmailAsync(string email, string subject, string htmlMessage)
        => SendAsync(email, subject, htmlMessage, null, CancellationToken.None);

    public async Task SendAsync(string recipient, string subject, string html, Guid? notificationId, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.SmtpHost))
            throw new InvalidOperationException("SMTP no configurado.");
        var localOnly = environment.IsDevelopment() && settings.AllowUnencryptedLocalhost
            && settings.SmtpHost is "localhost" or "127.0.0.1" or "::1";
        if (!localOnly && (string.IsNullOrWhiteSpace(settings.Username) || string.IsNullOrWhiteSpace(settings.Password)))
            throw new InvalidOperationException("Faltan las credenciales SMTP.");
        var sender = string.IsNullOrWhiteSpace(settings.FromAddress) ? settings.Username : settings.FromAddress;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, sender));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        if (notificationId is { } id)
            message.MessageId = $"{id:N}@{message.From.Mailboxes.First().Address.Split('@').Last()}";
        message.Body = new BodyBuilder { HtmlBody = html, TextBody = "Notificación de Northwind. Consulta la versión HTML para ver los detalles." }.ToMessageBody();
        using var smtp = new SmtpClient { Timeout = 30000 };
        var security = localOnly ? SecureSocketOptions.None
            : settings.SmtpPort == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await smtp.ConnectAsync(settings.SmtpHost, settings.SmtpPort, security, cancellationToken);
        if (!string.IsNullOrWhiteSpace(settings.Username))
            await smtp.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
        await smtp.SendAsync(message, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }
}
