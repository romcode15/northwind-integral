using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace NorthwindIntegral.Areas.Identity.Pages.Account.Manage;

public sealed class UserAccountModel(UserManager<IdentityUser> users) : PageModel
{
    public string Email { get; private set; } = "";
    public bool Confirmed { get; private set; }
    public bool Mfa { get; private set; }
    public string Roles { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        Email = user.Email ?? "";
        Confirmed = user.EmailConfirmed;
        Mfa = user.TwoFactorEnabled;
        Roles = string.Join(", ", await users.GetRolesAsync(user));
        return Page();
    }
}
