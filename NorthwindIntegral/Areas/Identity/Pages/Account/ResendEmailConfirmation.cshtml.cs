using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using NorthwindIntegral.Services;

namespace NorthwindIntegral.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class ResendEmailConfirmationModel(UserManager<IdentityUser> users,
    AccountConfirmationEmailSender confirmationEmails) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Introduce tu correo electrónico.")]
        [EmailAddress(ErrorMessage = "Introduce un correo electrónico válido.")]
        public string Email { get; set; } = "";
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await users.FindByEmailAsync(Input.Email);
        if (user is not null && !user.EmailConfirmed)
        {
            var token = await users.GenerateEmailConfirmationTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var callbackUrl = Url.Page("/Account/ConfirmEmail", pageHandler: null,
                values: new { area = "Identity", userId = user.Id, code }, protocol: Request.Scheme)
                ?? throw new InvalidOperationException("No se pudo construir el enlace de confirmación.");
            await confirmationEmails.SendAsync(Input.Email, callbackUrl);
        }
        // Identical response for unknown, confirmed and unconfirmed addresses.
        Submitted = true;
        return Page();
    }
}
