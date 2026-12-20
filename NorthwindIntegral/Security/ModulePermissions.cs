using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace NorthwindIntegral.Security;

public enum ModuleOperation { Read, Create, Edit, Delete }

public sealed record AppModule(string Key, string Title, string Group, string Description,
    string[] Readers, string[] Writers, string CardClass = "catalog", bool Business = true);

// The same matrix controls endpoints, navigation, dashboard cards and action buttons.
public static class ModulePermissions
{
    private static readonly string[] All = AppRoles.All;
    private static readonly string[] Staff = [AppRoles.Administrator, AppRoles.Seller, AppRoles.Reader];
    private static readonly string[] Editors = [AppRoles.Administrator, AppRoles.Seller];
    private static readonly string[] Admin = [AppRoles.Administrator];

    public static readonly IReadOnlyList<AppModule> Modules = [
        new("Products", "Productos", "Catálogo", "Precios, categorías y disponibilidad de productos.", All, Editors),
        new("Categories", "Categorías", "Catálogo", "Organiza y explora las familias de productos.", All, Editors),
        new("Customers", "Clientes", "Ventas", "Información de clientes y contactos comerciales.", Staff, Editors, "sales"),
        new("Orders", "Pedidos", "Ventas", "Registra pedidos y consulta su información de envío.", Staff, Editors, "sales"),
        new("OrderDetails", "Detalles de pedidos", "Ventas", "Productos, cantidades y precios de cada pedido.", Staff, Editors, "sales"),
        new("Suppliers", "Proveedores", "Proveedores y envíos", "Contactos y datos de abastecimiento.", Staff, Admin, "sales"),
        new("Shippers", "Transportistas", "Proveedores y envíos", "Empresas responsables del transporte.", Staff, Admin, "sales"),
        new("Employees", "Empleados", "Equipo y territorios", "Datos del equipo y relaciones de supervisión.", Admin, Admin, "team"),
        new("EmployeeTerritories", "Asignaciones de territorios", "Equipo y territorios", "Responsabilidades territoriales del equipo.", Admin, Admin, "team"),
        new("Territories", "Territorios", "Equipo y territorios", "Territorios y regiones de la organización.", Admin, Admin, "team"),
        new("Regions", "Regiones", "Equipo y territorios", "Regiones utilizadas en la distribución territorial.", Admin, Admin, "team"),
        new("UsStates", "Estados de EE. UU.", "Equipo y territorios", "Información geográfica de referencia.", Admin, Admin, "team"),
        new("Reports", "Análisis de datos", "Análisis", "Consultas avanzadas de productos, clientes y ventas.", Staff, [], "sales", false),
        new("Access", "Usuarios y perfiles", "Administración", "Asigna y retira perfiles de acceso de forma controlada.", Admin, Admin, "team", false),
        new("Notifications", "Notificaciones", "Administración", "Revisa los envíos y reintenta los mensajes fallidos.", Admin, Admin, "team", false)
    ];

    public static AppModule? Find(string key) => Modules.FirstOrDefault(m => m.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

    public static bool Allows(ClaimsPrincipal user, string key, ModuleOperation operation = ModuleOperation.Read)
    {
        if (user.Identity?.IsAuthenticated != true || Find(key) is not { } module) return false;
        if (!module.Readers.Any(user.IsInRole)) return false;
        return operation switch
        {
            ModuleOperation.Read => true,
            ModuleOperation.Create or ModuleOperation.Edit => module.Writers.Any(user.IsInRole),
            ModuleOperation.Delete => user.IsInRole(AppRoles.Administrator),
            _ => false
        };
    }

    public static string Profile(ClaimsPrincipal user) => AppRoles.All.FirstOrDefault(user.IsInRole) ?? "Sin perfil";
    public static string Policy(string module, ModuleOperation operation) => $"Module:{module}:{operation}";

    public static void Register(AuthorizationOptions options)
    {
        foreach (var module in Modules)
            foreach (var operation in Enum.GetValues<ModuleOperation>())
                options.AddPolicy(Policy(module.Key, operation), policy => policy.RequireAuthenticatedUser()
                    .AddRequirements(new ModulePermissionRequirement(module.Key, operation)));
    }
}

public sealed record ModulePermissionRequirement(string Module, ModuleOperation Operation) : IAuthorizationRequirement;

public sealed class ModulePermissionHandler : AuthorizationHandler<ModulePermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ModulePermissionRequirement requirement)
    {
        if (ModulePermissions.Allows(context.User, requirement.Module, requirement.Operation)) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class ModulePermissionAttribute(string module, ModuleOperation operation = ModuleOperation.Read)
    : AuthorizeAttribute(ModulePermissions.Policy(module, operation));
