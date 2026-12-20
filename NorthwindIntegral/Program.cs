using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Security;
using NorthwindIntegral.Services;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(options => options.Conventions.AuthorizeAreaPage("Identity",
    "/Account/Manage/DeletePersonalData", "SelfServiceAccountDeletion"));
var businessConnection = builder.Configuration.GetConnectionString("NorthwindDb")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:NorthwindDb en User Secrets.");
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseNpgsql(businessConnection));
builder.Services.AddDbContext<ApplicationIdentityContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("NorthwindIdentity") ?? businessConnection,
        postgres => postgres.MigrationsHistoryTable("__IdentityMigrationsHistory")));
builder.Services.AddDbContext<NotificationContext>(options =>
    options.UseNpgsql(businessConnection,
        postgres => postgres.MigrationsHistoryTable("__NotificationMigrationsHistory")));

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationIdentityContext>()
    .AddErrorDescriber<SpanishIdentityErrors>();

var googleId = builder.Configuration["Authentication:Google:ClientId"];
var googleSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleId) && !string.IsNullOrWhiteSpace(googleSecret))
{
    builder.Services.AddAuthentication().AddGoogle(options =>
    {
        options.ClientId = googleId;
        options.ClientSecret = googleSecret;
        options.SaveTokens = false;
        options.Events.OnRemoteFailure = context =>
        {
            // The provider still validates state and correlation. Failed callbacks
            // return to login without exposing exceptions or creating a session.
            context.HandleResponse();
            context.Response.Redirect("/Identity/Account/Login?externalError=google");
            return Task.CompletedTask;
        };
    });
}
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.Events.OnValidatePrincipal = PermissionSessionValidator.ValidateAsync;
});
builder.Services.AddSingleton<IAuthorizationHandler, ModulePermissionHandler>();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    ModulePermissions.Register(options);
    options.AddPolicy("SelfServiceAccountDeletion", policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => !context.User.IsInRole(AppRoles.Administrator)));
});
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<EmailTemplateRenderer>();
builder.Services.AddTransient<SmtpEmailSender>();
builder.Services.AddTransient<IEmailSender, QueuedEmailSender>();
builder.Services.AddScoped<AccountConfirmationEmailSender>();
builder.Services.AddScoped<OrderNotificationService>();
builder.Services.AddScoped<NotificationDispatcher>();
builder.Services.AddHostedService<NotificationWorker>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity"))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Login pages need CSS, JavaScript and images before a user is authenticated.
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapRazorPages().WithStaticAssets();

if (args.Contains("--initialize-database", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationIdentityContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<NotificationContext>().Database.MigrateAsync();
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, app.Configuration, app.Environment);
    return;
}
app.Run();

public partial class Program;
