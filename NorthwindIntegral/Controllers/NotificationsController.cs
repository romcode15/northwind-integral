using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NorthwindIntegral.Data;
using NorthwindIntegral.Security;
using NorthwindIntegral.Services;

namespace NorthwindIntegral.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public sealed class NotificationsController(NotificationContext context, IOptions<EmailOptions> options) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["SmtpEnabled"] = options.Value.Enabled;
        return View(await context.EmailNotifications.AsNoTracking().OrderByDescending(n => n.CreatedAtUtc)
            .Select(n => new NotificationSummary(n.Id, n.OrderId, n.Kind, n.Status, n.AttemptCount,
                n.CreatedAtUtc, n.SentAtUtc, n.LastError)).Take(100).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retry(Guid id)
    {
        var now = DateTime.UtcNow;
        await context.EmailNotifications.Where(n => n.Id == id && n.Status == "Failed"
                && (n.LockedUntilUtc == null || n.LockedUntilUtc < now))
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.Status, "Pending")
                .SetProperty(n => n.AttemptCount, 0).SetProperty(n => n.NextAttemptAtUtc, now)
                .SetProperty(n => n.LastError, (string?)null));
        return RedirectToAction(nameof(Index));
    }
}

public sealed record NotificationSummary(Guid Id, short? OrderId, string Kind, string Status, int AttemptCount,
    DateTime CreatedAtUtc, DateTime? SentAtUtc, string? LastError);
