using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace NorthwindIntegral.Data;

public sealed class ApplicationIdentityContext(DbContextOptions<ApplicationIdentityContext> options)
    : IdentityDbContext<IdentityUser>(options);
