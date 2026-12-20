using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NorthwindIntegral.Data;

namespace NorthwindIntegral.Services;

public sealed class NotificationDispatcher(NotificationContext context, SmtpEmailSender smtp,
    IOptions<EmailOptions> options, ILogger<NotificationDispatcher> logger)
{
    public async Task<int> DispatchAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled) return 0;
        var now = DateTime.UtcNow;
        var candidates = await context.EmailNotifications.AsNoTracking()
            .Where(n => n.Status != "Sent" && n.AttemptCount < options.Value.MaxAttempts
                && n.NextAttemptAtUtc <= now && (n.LockedUntilUtc == null || n.LockedUntilUtc < now))
            .OrderBy(n => n.CreatedAtUtc).Select(n => n.Id).Take(10).ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var id in candidates)
        {
            var lockId = Guid.NewGuid();
            now = DateTime.UtcNow;
            // Atomic compare-and-set: concurrent workers cannot claim the same live lease.
            var claimed = await context.EmailNotifications
                .Where(n => n.Id == id && n.Status != "Sent" && n.AttemptCount < options.Value.MaxAttempts
                    && n.NextAttemptAtUtc <= now && (n.LockedUntilUtc == null || n.LockedUntilUtc < now))
                .ExecuteUpdateAsync(set => set.SetProperty(n => n.LockId, lockId)
                    .SetProperty(n => n.LockedUntilUtc, now.AddMinutes(5))
                    .SetProperty(n => n.AttemptCount, n => n.AttemptCount + 1), cancellationToken);
            if (claimed == 0) continue;
            var notification = await context.EmailNotifications.AsNoTracking().SingleAsync(n => n.Id == id, cancellationToken);
            try
            {
                var recipient = string.IsNullOrWhiteSpace(notification.Recipient)
                    ? options.Value.NotificationRecipient : notification.Recipient;
                await smtp.SendAsync(recipient, notification.Subject, notification.HtmlBody, notification.Id, cancellationToken);
                await context.EmailNotifications.Where(n => n.Id == id && n.LockId == lockId)
                    .ExecuteUpdateAsync(set => set.SetProperty(n => n.Status, "Sent")
                        .SetProperty(n => n.SentAtUtc, DateTime.UtcNow).SetProperty(n => n.LastError, (string?)null)
                        .SetProperty(n => n.LockId, (Guid?)null).SetProperty(n => n.LockedUntilUtc, (DateTime?)null)
                        .SetProperty(n => n.HtmlBody, notification.Kind == "Identity" ? "" : notification.HtmlBody), cancellationToken);
                sent++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception exception)
            {
                // Never log server replies, message bodies, addresses, credentials or confirmation tokens.
                logger.LogWarning("Notificación {NotificationId}: envío fallido ({ErrorType}).", id, exception.GetType().Name);
                var next = DateTime.UtcNow.AddSeconds(Math.Clamp(options.Value.RetrySeconds, 1, 86400)
                    * Math.Pow(2, Math.Min(notification.AttemptCount - 1, 5)));
                await context.EmailNotifications.Where(n => n.Id == id && n.LockId == lockId)
                    .ExecuteUpdateAsync(set => set.SetProperty(n => n.Status, "Failed")
                        .SetProperty(n => n.LastError, "smtp_delivery_failed").SetProperty(n => n.NextAttemptAtUtc, next)
                        .SetProperty(n => n.LockId, (Guid?)null).SetProperty(n => n.LockedUntilUtc, (DateTime?)null), cancellationToken);
            }
        }
        return sent;
    }
}
