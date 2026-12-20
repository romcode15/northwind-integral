namespace NorthwindIntegral.Security;

public static class AppRoles
{
    public const string Administrator = "Administrador";
    public const string Seller = "Vendedor";
    public const string Customer = "Cliente";
    public const string Reader = "Consulta";

    public static readonly string[] All = [Administrator, Seller, Customer, Reader];

    public static string Describe(string role) => role switch
    {
        Administrator => "Gestiona todos los módulos, los usuarios y las eliminaciones.",
        Seller => "Consulta el catálogo y registra y modifica productos, categorías, clientes y pedidos.",
        Customer => "Consulta los productos y las categorías del catálogo.",
        Reader => "Consulta catálogo, ventas, proveedores, envíos y análisis sin modificar registros.",
        _ => "Acceso pendiente de asignación."
    };
}
