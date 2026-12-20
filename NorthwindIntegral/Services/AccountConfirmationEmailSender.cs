using System.Globalization;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace NorthwindIntegral.Services;

public sealed class AccountConfirmationEmailSender(EmailTemplateRenderer templates, IEmailSender email)
{
    public Task SendAsync(string recipient, string confirmationUrl)
        => email.SendEmailAsync(recipient, "Confirma tu correo · Northwind Integral",
            templates.Render("IdentityMessage", new Dictionary<string, string>
            {
                ["Title"] = "Confirma tu correo",
                ["Message"] = "Solo falta un paso para acceder a tu cuenta. Confirma tu dirección de correo y completa tu registro en Northwind Integral.",
                ["Link"] = confirmationUrl,
                ["Action"] = "Confirmar mi correo",
                ["GeneratedAt"] = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture)
            }));
}
