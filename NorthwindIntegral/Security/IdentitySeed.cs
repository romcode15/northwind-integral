using Microsoft.AspNetCore.Identity;

namespace NorthwindIntegral.Security;

public static class IdentitySeed
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in new[] { AppRoles.Administrator, AppRoles.Seller })
            if (!await roles.RoleExistsAsync(name)) Check(await roles.CreateAsync(new IdentityRole(name)));

        // Explicit provisioning is available only in the local laboratory.
        if (!environment.IsDevelopment()) return;
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var (section, role) in new[] { ("BootstrapAdmin", AppRoles.Administrator), ("DemoSeller", AppRoles.Seller) })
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
            if (!await users.IsInRoleAsync(user, role)) Check(await users.AddToRoleAsync(user, role));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("No se pudo inicializar Identity: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
