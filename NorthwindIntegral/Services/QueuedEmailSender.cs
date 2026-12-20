using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Services;

// Identity produces its own encoded confirmation/password-reset HTML.
public sealed class QueuedEmailSender(NotificationContext context) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        context.EmailNotifications.Add(new EmailNotification
        {
            EventKey = "identity:" + Guid.NewGuid().ToString("N"),
            Kind = "Identity",
            Recipient = email,
            Subject = subject,
            HtmlBody = htmlMessage
        });
        await context.SaveChangesAsync();
    }
}
