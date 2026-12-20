using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Services;

public sealed class OrderNotificationService(EmailTemplateRenderer templates, IOptions<EmailOptions> options)
{
    public async Task<EmailNotification> CreateAsync(NorthwindContext context, Order order, Guid operationId)
    {
        var customer = order.CustomerId is null ? null : await context.Customers.AsNoTracking()
            .Where(c => c.CustomerId == order.CustomerId).Select(c => c.CompanyName).FirstOrDefaultAsync();
        var now = DateTime.UtcNow;
        return new EmailNotification
        {
            EventKey = "order.created:" + operationId.ToString("N"),
            OrderId = order.OrderId,
            Recipient = options.Value.NotificationRecipient,
            Subject = $"Northwind · Pedido {order.OrderId} registrado",
            HtmlBody = templates.Render("OrderCreated", new Dictionary<string, string>
            {
                ["OrderId"] = order.OrderId.ToString(CultureInfo.InvariantCulture),
                ["Customer"] = customer ?? "Sin cliente asignado",
                ["OrderDate"] = order.OrderDate?.ToString("dd/MM/yyyy") ?? "Sin especificar",
                ["RequiredDate"] = order.RequiredDate?.ToString("dd/MM/yyyy") ?? "Sin especificar",
                ["Destination"] = string.Join(", ", new[] { order.ShipName, order.ShipCity, order.ShipCountry }.Where(x => !string.IsNullOrWhiteSpace(x))),
                ["Freight"] = order.Freight?.ToString("N2", CultureInfo.InvariantCulture) ?? "Sin especificar",
                ["GeneratedAt"] = now.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture)
            }),
            CreatedAtUtc = now,
            NextAttemptAtUtc = now
        };
    }
}
