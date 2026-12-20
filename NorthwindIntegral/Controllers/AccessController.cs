using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;
using NorthwindIntegral.Security;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Access")]
public sealed class AccessController(UserManager<IdentityUser> users, ApplicationIdentityContext database,
    ILogger<AccessController> logger) : Controller
{
    public async Task<IActionResult> Index(string? search, string? role, int page = 1)
    {
        var query = users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(u => u.Email != null && EF.Functions.ILike(u.Email, "%" + search + "%"));
        }
        if (!string.IsNullOrEmpty(role))
        {
            if (!AppRoles.All.Contains(role)) return BadRequest();
            query = query.Where(u => database.UserRoles.Any(ur => ur.UserId == u.Id
                && database.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }
        var count = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(count / 15d));
        page = Math.Clamp(page, 1, pages);
        var rows = new List<UserAccessSummary>();
        foreach (var user in await query.OrderBy(u => u.Email).ThenBy(u => u.Id).Skip((page - 1) * 15).Take(15).ToListAsync())
            rows.Add(new(user.Id, user.Email ?? "", user.EmailConfirmed, user.TwoFactorEnabled, (await users.GetRolesAsync(user)).ToArray()));
        return View(new UsersPage(rows, search, role, page, pages, count, users.GetUserId(User) ?? ""));
    }

    public async Task<IActionResult> Edit(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var roles = (await users.GetRolesAsync(user)).ToArray();
        return View(new EditUserRole { Id = user.Id, Email = user.Email ?? "", CurrentRoles = roles,
            Role = AppRoles.All.FirstOrDefault(roles.Contains) ?? AppRoles.Customer, IsOwnAccount = user.Id == users.GetUserId(User) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Role")] EditUserRole model)
    {
        var user = await users.FindByIdAsync(model.Id);
        if (user is null) return NotFound();
        model.Email = user.Email ?? "";
        model.IsOwnAccount = user.Id == users.GetUserId(User);
        model.CurrentRoles = (await users.GetRolesAsync(user)).ToArray();
        if (!AppRoles.All.Contains(model.Role)) ModelState.AddModelError(nameof(model.Role), "Selecciona un perfil válido.");
        if (model.IsOwnAccount) ModelState.AddModelError(string.Empty, "Tu perfil debe ser administrado por otro administrador.");
        if (!ModelState.IsValid) return View(model);

        await using var transaction = await database.Database.BeginTransactionAsync();
        // Serialize profile changes so concurrent requests cannot remove the last administrator.
        await database.Roles.FromSqlRaw("SELECT * FROM \"AspNetRoles\" ORDER BY \"Id\" FOR UPDATE").ToListAsync();
        var actor = await users.GetUserAsync(User);
        if (actor is null || !await users.IsInRoleAsync(actor, AppRoles.Administrator)) return Forbid();
        model.CurrentRoles = (await users.GetRolesAsync(user)).ToArray();
        if (model.CurrentRoles.Contains(AppRoles.Administrator) && model.Role != AppRoles.Administrator
            && (await users.GetUsersInRoleAsync(AppRoles.Administrator)).Count <= 1)
        {
            ModelState.AddModelError(string.Empty, "Debe permanecer al menos un administrador en el sistema.");
            return View(model);
        }
        if (model.CurrentRoles.Length == 1 && model.CurrentRoles[0] == model.Role)
        {
            TempData["Success"] = "La cuenta ya tiene ese perfil. No se realizaron cambios.";
            return RedirectToAction(nameof(Index));
        }
        var result = model.CurrentRoles.Length == 0 ? IdentityResult.Success : await users.RemoveFromRolesAsync(user, model.CurrentRoles);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, model.Role);
        if (result.Succeeded) result = await PermissionSessionValidator.InvalidateAsync(users, user);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "No se pudo actualizar el perfil. Actualiza la página e inténtalo de nuevo.");
            return View(model);
        }
        await transaction.CommitAsync();
        logger.LogInformation("Perfil actualizado por {ActorId} para {UserId}: {Profile}.", users.GetUserId(User), user.Id, model.Role);
        TempData["Success"] = "Perfil actualizado. Se retiraron los permisos anteriores y la cuenta deberá volver a iniciar sesión.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Permissions() => View(ModulePermissions.Modules);
}
