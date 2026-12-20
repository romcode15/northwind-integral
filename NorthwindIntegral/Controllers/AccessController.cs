using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Security;

namespace NorthwindIntegral.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public sealed class AccessController(UserManager<IdentityUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var rows = new List<UserAccessSummary>();
        foreach (var user in await users.Users.OrderBy(u => u.Email).Take(100).ToListAsync())
            rows.Add(new(user.Id, user.Email ?? "", user.EmailConfirmed, user.TwoFactorEnabled,
                string.Join(", ", await users.GetRolesAsync(user))));
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantSeller(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var result = await users.AddToRoleAsync(user, AppRoles.Seller);
        if (!result.Succeeded && !await users.IsInRoleAsync(user, AppRoles.Seller))
            return Problem("No se pudo asignar el permiso de vendedor.");
        // Invalidate old cookies so the role is loaded on the next sign-in.
        await users.UpdateSecurityStampAsync(user);
        TempData["Success"] = "Permiso de vendedor asignado. El usuario debe volver a iniciar sesión.";
        return RedirectToAction(nameof(Index));
    }
}

public sealed record UserAccessSummary(string Id, string Email, bool Confirmed, bool Mfa, string Roles);
