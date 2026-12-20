using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;

namespace NorthwindIntegral.Security;

// A separate version invalidates role changes immediately without interrupting MFA setup,
// whose authenticator-key operations legitimately change Identity's security stamp.
public static class PermissionSessionValidator
{
    public const string VersionClaim = "Northwind.PermissionVersion";

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true) return;
        var id = context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id)) { context.RejectPrincipal(); return; }
        var database = context.HttpContext.RequestServices.GetRequiredService<ApplicationIdentityContext>();
        var version = await database.UserClaims.AsNoTracking().Where(c => c.UserId == id && c.ClaimType == VersionClaim)
            .Select(c => c.ClaimValue).FirstOrDefaultAsync(context.HttpContext.RequestAborted);
        if (!string.Equals(version, context.Principal.FindFirstValue(VersionClaim), StringComparison.Ordinal))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    }

    public static async Task<IdentityResult> InvalidateAsync(UserManager<IdentityUser> users, IdentityUser user)
    {
        var versions = (await users.GetClaimsAsync(user)).Where(c => c.Type == VersionClaim).ToArray();
        var result = versions.Length == 0 ? IdentityResult.Success : await users.RemoveClaimsAsync(user, versions);
        if (result.Succeeded) result = await users.AddClaimAsync(user, new Claim(VersionClaim, Guid.NewGuid().ToString("N")));
        if (result.Succeeded) result = await users.UpdateSecurityStampAsync(user);
        return result;
    }
}
