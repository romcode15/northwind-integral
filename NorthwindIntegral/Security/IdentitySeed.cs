using Microsoft.AspNetCore.Identity;

namespace NorthwindIntegral.Security;

public static class IdentitySeed
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in AppRoles.All)
            if (!await roles.RoleExistsAsync(name)) Check(await roles.CreateAsync(new IdentityRole(name)));

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        // Existing accounts without a role receive only catalogue access.
        foreach (var user in users.Users.ToList())
            if ((await users.GetRolesAsync(user)).Count == 0)
            {
                Check(await users.AddToRoleAsync(user, AppRoles.Customer));
                Check(await PermissionSessionValidator.InvalidateAsync(users, user));
            }

        // Explicit account provisioning is available only in Development.
        if (!environment.IsDevelopment()) return;
        foreach (var (section, role) in new[] { ("BootstrapAdmin", AppRoles.Administrator), ("DemoSeller", AppRoles.Seller),
            ("DemoCustomer", AppRoles.Customer), ("DemoReader", AppRoles.Reader) })
        {
            var email = configuration[$"{section}:Email"];
            var password = configuration[$"{section}:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) continue;
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                Check(await users.CreateAsync(user, password));
            }
            if (!await users.IsInRoleAsync(user, role))
            {
                Check(await users.AddToRoleAsync(user, role));
                Check(await PermissionSessionValidator.InvalidateAsync(users, user));
            }
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("No se pudo inicializar Identity: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
