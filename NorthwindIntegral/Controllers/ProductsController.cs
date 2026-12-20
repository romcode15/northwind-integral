using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

public class ProductsController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Product> Query() => Context.Products.Include(x => x.Category).Include(x => x.Supplier);

    // Cada opción conserva una consulta completa de los bloques I a VII del taller.
    public async Task<IActionResult> Index(int page = 1, int? ejercicio = null)
    {
        ViewBag.Exercises = LinqExercise.Available;

        if (ejercicio is null)
            return View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.ProductId), page));

        var exercise = LinqExercise.Available.FirstOrDefault(x => x.Number == ejercicio.Value);
        if (exercise is null)
            return BadRequest("Selecciona un ejercicio disponible del 01 al 50.");

        ViewBag.Exercise = exercise;
        var productos = Query().AsNoTracking();

        switch (ejercicio.Value)
        {
            case 1:
                productos = productos
                    .Where(p => p.UnitsInStock > 0 && p.UnitPrice > 30)
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(6);
                break;
            case 2:
                productos = productos
                    .Where(p => EF.Functions.ILike(p.ProductName, "%choco%")
                        && p.Category != null && p.Category.Description != null
                        && EF.Functions.ILike(p.Category.Description, "%sweet%"))
                    .OrderBy(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId);
                break;
            case 3:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "Japan"
                        && p.UnitPrice >= 20)
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(3);
                break;
            case 4:
                productos = productos
                    .Where(p => p.UnitsInStock > 0 && p.Category != null
                        && p.Category.Description != null && p.Category.Description.EndsWith("ales"))
                    .OrderByDescending(p => p.UnitsInStock)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(4);
                break;
            case 5:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.CompanyName.EndsWith("Ltd.")
                        && p.UnitPrice > 10)
                    .OrderBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            case 6:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.City == "Paris"
                        && EF.Functions.ILike(p.ProductName, "%e"))
                    .OrderBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(3);
                break;
            case 7:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "France"
                        && p.Category != null && p.Category.Description != null
                        && EF.Functions.ILike(p.Category.Description, "%chees%"))
                    .OrderBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId);
                break;
            case 8:
                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName == "Seafood"
                        && p.Supplier != null
                        && (p.Supplier.Country == "Sweden" || p.Supplier.Country == "Germany"))
                    .OrderBy(p => p.Supplier!.Country)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId);
                break;
            case 9:
                productos = productos
                    .Where(p => p.UnitsInStock > 0 && p.Supplier != null && p.Supplier.Address != null
                        && EF.Functions.ILike(p.Supplier.Address, "%rue%"))
                    .OrderByDescending(p => p.Supplier!.City)
                    .ThenBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId);
                break;
            case 10:
                productos = productos
                    .Where(p => p.QuantityPerUnit != null && p.QuantityPerUnit.Contains("bottle")
                        && p.UnitPrice > 10)
                    .OrderBy(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            case 11:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.ContactTitle != null
                        && EF.Functions.ILike(p.Supplier.ContactTitle, "%sales%")
                        && p.UnitPrice > 10)
                    .OrderBy(p => p.Supplier!.ContactTitle)
                    .ThenByDescending(p => p.Supplier!.Country)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId);
                break;
            case 12:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "Italy"
                        && p.UnitPrice >= 10)
                    .OrderBy(p => p.Supplier!.City)
                    .ThenByDescending(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId)
                    .Take(6);
                break;
            case 13:
                productos = productos
                    .Where(p => p.UnitsInStock > 0 && p.Category != null
                        && p.Category.Description != null
                        && EF.Functions.ILike(p.Category.Description, "%meats%"))
                    .OrderByDescending(p => p.UnitsInStock)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId);
                break;
            case 14:
                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName.Contains("/")
                        && p.UnitPrice > 20)
                    .OrderByDescending(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId);
                break;
            case 15:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Phone != null
                        && p.Supplier.Phone.Contains("(") && p.UnitPrice > 40)
                    .OrderBy(p => p.Supplier!.Country)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId)
                    .Take(6);
                break;
            case 16:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "Brazil"
                        && p.Category != null && p.Category.Description != null
                        && p.Category.Description.EndsWith("ales"))
                    .OrderBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(3);
                break;
            case 17:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.CompanyName.Contains("Trading")
                        && p.UnitPrice > 10)
                    .OrderByDescending(p => p.Supplier!.CompanyName)
                    .ThenBy(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId);
                break;
            case 18:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "Canada"
                        && p.UnitsInStock > 0)
                    .OrderBy(p => p.Supplier!.Region)
                    .ThenByDescending(p => p.Supplier!.City)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId);
                break;
            case 19:
                productos = productos
                    .Where(p => p.Category != null && p.Category.Description != null
                        && EF.Functions.ILike(p.Category.Description, "%desserts%")
                        && p.UnitPrice > 20)
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(4);
                break;
            case 20:
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "France"
                        && p.ProductName.EndsWith("e") && p.UnitPrice > 15)
                    .OrderBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.Supplier!.City)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId);
                break;
            case 21:
            {
                int pagina = 2;
                int registrosPorPagina = 5;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName == "Beverages")
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 22:
            {
                int pagina = 2;
                int registrosPorPagina = 4;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName == "Seafood")
                    .OrderBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 23:
            {
                int omitidos = 2;
                int registrosPorPagina = 2;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "France")
                    .OrderByDescending(p => p.Supplier!.City)
                    .ThenBy(p => p.Supplier!.CompanyName)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 24:
            {
                int pagina = 2;
                int registrosPorPagina = 3;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "Germany")
                    .OrderBy(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.UnitsInStock)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 25:
            {
                int pagina = 3;
                int registrosPorPagina = 5;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => EF.Functions.ILike(p.ProductName, "%a%"))
                    .OrderBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 26:
            {
                int pagina = 4;
                int registrosPorPagina = 5;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.UnitPrice > 10 && p.UnitsInStock > 0)
                    .OrderBy(p => p.Category!.CategoryName)
                    .ThenByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 27:
            {
                int pagina = 2;
                int registrosPorPagina = 5;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName == "Confections")
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 28:
            {
                int pagina = 2;
                int registrosPorPagina = 4;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.UnitPrice >= 20 && p.UnitsInStock > 0)
                    .OrderByDescending(p => p.UnitsInStock)
                    .ThenBy(p => p.UnitPrice)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 29:
            {
                int omitidos = 2;
                int registrosPorPagina = 2;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "UK")
                    .OrderBy(p => p.Supplier!.CompanyName)
                    .ThenByDescending(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 30:
            {
                int pagina = 3;
                int registrosPorPagina = 3;
                int omitidos = (pagina - 1) * registrosPorPagina;
                ViewBag.PaginaEjercicio = pagina;
                ViewBag.TamanoPaginaEjercicio = registrosPorPagina;
                ViewBag.RegistrosOmitidos = omitidos;
                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "USA")
                    .OrderBy(p => p.Supplier!.City)
                    .ThenByDescending(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Skip(omitidos)
                    .Take(registrosPorPagina);
                break;
            }
            case 31:
            {
                ViewBag.TotalProductos = await Context.Products.CountAsync();
                ViewBag.ProductosConStock = await Context.Products
                    .CountAsync(p => p.UnitsInStock > 0);
                ViewBag.ProductosPrecioMayor30 = await Context.Products
                    .CountAsync(p => p.UnitPrice > 30);

                productos = productos
                    .Where(p => p.UnitsInStock > 0)
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            }
            case 32:
            {
                ViewBag.ReporteCategorias = await Context.Categories
                    .AsNoTracking()
                    .Select(c => new ResumenLinq
                    {
                        Nombre = c.CategoryName,
                        Cantidad = c.Products.Count()
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Nombre)
                    .ToListAsync();

                productos = productos
                    .Where(p => p.Category != null && p.Category.CategoryName == "Beverages")
                    .OrderByDescending(p => p.UnitPrice)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            }
            case 33:
            {
                ViewBag.ReporteProveedores = await Context.Suppliers
                    .AsNoTracking()
                    .Select(s => new ResumenLinq
                    {
                        Nombre = s.CompanyName,
                        Cantidad = s.Products.Count()
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Nombre)
                    .Take(5)
                    .ToListAsync();

                productos = productos
                    .Where(p => p.Supplier != null && p.Supplier.Country == "France")
                    .OrderBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            }
            case 34:
            {
                ViewBag.ReporteStockCategorias = await Context.Categories
                    .AsNoTracking()
                    .Select(c => new ResumenLinq
                    {
                        Nombre = c.CategoryName,
                        Cantidad = c.Products.Count(),
                        Unidades = c.Products.Sum(p => (int?)p.UnitsInStock) ?? 0
                    })
                    .OrderByDescending(r => r.Unidades)
                    .ThenBy(r => r.Nombre)
                    .ToListAsync();

                productos = productos
                    .OrderByDescending(p => p.UnitsInStock)
                    .ThenBy(p => p.ProductName)
                    .ThenBy(p => p.ProductId)
                    .Take(5);
                break;
            }
            case 35:
            {
                ViewBag.ReportePaises = await Context.Products
                    .AsNoTracking()
                    .Where(p => p.Supplier != null)
                    .GroupBy(p => p.Supplier!.Country)
                    .Select(g => new ResumenLinq
                    {
                        Nombre = g.Key ?? "Sin país",
                        Cantidad = g.Count(),
                        PrecioPromedio = g.Average(p => p.UnitPrice)
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Nombre)
                    .Take(5)
                    .ToListAsync();

                productos = productos
                    .Where(p => p.UnitPrice > 20)
                    .OrderBy(p => p.ProductId)
                    .Take(5);
                break;
            }
            case 36:
            {
                ViewBag.ReporteProductosJoin = await Context.Products
                    .AsNoTracking()
                    .Join(Context.Categories.AsNoTracking(),
                        p => p.CategoryId,
                        c => (short?)c.CategoryId,
                        (p, c) => new ReporteProductoLinq
                        {
                            ProductId = p.ProductId,
                            Producto = p.ProductName,
                            Categoria = c.CategoryName,
                            Precio = p.UnitPrice
                        })
                    .OrderByDescending(r => r.Precio)
                    .ThenBy(r => r.Producto)
                    .ThenBy(r => r.ProductId)
                    .Take(7)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 37:
            {
                ViewBag.ReporteProductosJoin = await Context.Products
                    .AsNoTracking()
                    .Join(Context.Suppliers.AsNoTracking()
                            .Where(s => s.Country == "UK"),
                        p => p.SupplierId,
                        s => (short?)s.SupplierId,
                        (p, s) => new ReporteProductoLinq
                        {
                            ProductId = p.ProductId,
                            Producto = p.ProductName,
                            Proveedor = s.CompanyName,
                            Ciudad = s.City,
                            Precio = p.UnitPrice
                        })
                    .OrderBy(r => r.Ciudad)
                    .ThenByDescending(r => r.Precio)
                    .ThenBy(r => r.ProductId)
                    .Take(5)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 38:
            {
                ViewBag.ReporteCategoriasJoin = await Context.Categories
                    .AsNoTracking()
                    .Join(Context.Products.AsNoTracking(),
                        c => (short?)c.CategoryId,
                        p => p.CategoryId,
                        (c, p) => new
                        {
                            c.CategoryId,
                            c.CategoryName,
                            p.ProductId
                        })
                    .GroupBy(x => new { x.CategoryId, x.CategoryName })
                    .Select(g => new ResumenLinq
                    {
                        Nombre = g.Key.CategoryName,
                        Cantidad = g.Count()
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Nombre)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 39:
            {
                ViewBag.ReportePaisesJoin = await Context.Suppliers
                    .AsNoTracking()
                    .Join(Context.Products.AsNoTracking(),
                        s => (short?)s.SupplierId,
                        p => p.SupplierId,
                        (s, p) => new
                        {
                            Pais = s.Country,
                            p.ProductId
                        })
                    .GroupBy(x => x.Pais)
                    .Select(g => new ResumenLinq
                    {
                        Nombre = g.Key ?? "Sin país",
                        Cantidad = g.Count()
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Nombre)
                    .Take(5)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 40:
            {
                ViewBag.ReporteProductosJoin = await Context.Products
                    .AsNoTracking()
                    .Where(p => p.UnitPrice > 10)
                    .Join(Context.Suppliers.AsNoTracking()
                            .Where(s => s.Country == "Germany"),
                        p => p.SupplierId,
                        s => (short?)s.SupplierId,
                        (p, s) => new ReporteProductoLinq
                        {
                            ProductId = p.ProductId,
                            Producto = p.ProductName,
                            Proveedor = s.CompanyName,
                            Ciudad = s.City,
                            CargoContacto = s.ContactTitle,
                            Precio = p.UnitPrice
                        })
                    .OrderBy(r => r.Proveedor)
                    .ThenByDescending(r => r.Precio)
                    .ThenBy(r => r.ProductId)
                    .Take(6)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 41:
            {
                ViewBag.ReportePedidos = await Context.Orders
                    .AsNoTracking()
                    .Where(o => o.OrderDate != null)
                    .Join(Context.Customers.AsNoTracking(),
                        o => o.CustomerId,
                        c => c.CustomerId,
                        (o, c) => new ReportePedidoLinq
                        {
                            PedidoId = o.OrderId,
                            Fecha = o.OrderDate,
                            Cliente = c.CompanyName,
                            Pais = c.Country
                        })
                    .OrderByDescending(r => r.Fecha)
                    .ThenByDescending(r => r.PedidoId)
                    .Take(8)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 42:
            {
                ViewBag.ReportePedidos = await Context.Orders
                    .AsNoTracking()
                    .Where(o => o.OrderDate != null && o.ShipVia != null)
                    .Join(Context.Shippers.AsNoTracking(),
                        o => o.ShipVia,
                        s => (short?)s.ShipperId,
                        (o, s) => new ReportePedidoLinq
                        {
                            PedidoId = o.OrderId,
                            Fecha = o.OrderDate,
                            Transportista = s.CompanyName,
                            CiudadDestino = o.ShipCity
                        })
                    .OrderByDescending(r => r.Fecha)
                    .ThenByDescending(r => r.PedidoId)
                    .Take(10)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 43:
            {
                ViewBag.ReportePedidos = await Context.Orders
                    .AsNoTracking()
                    .Where(o => o.OrderDate != null)
                    .Join(Context.Employees.AsNoTracking(),
                        o => o.EmployeeId,
                        e => (short?)e.EmployeeId,
                        (o, e) => new ReportePedidoLinq
                        {
                            PedidoId = o.OrderId,
                            Fecha = o.OrderDate,
                            NombreEmpleado = e.FirstName,
                            ApellidoEmpleado = e.LastName
                        })
                    .OrderByDescending(r => r.Fecha)
                    .ThenByDescending(r => r.PedidoId)
                    .Take(7)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 44:
            {
                ViewBag.ReporteVentas = await Context.OrderDetails
                    .AsNoTracking()
                    .Join(Context.Products.AsNoTracking(),
                        d => d.ProductId,
                        p => p.ProductId,
                        (d, p) => new ReporteVentaLinq
                        {
                            PedidoId = d.OrderId,
                            ProductId = p.ProductId,
                            Producto = p.ProductName,
                            Cantidad = (int)d.Quantity,
                            PrecioUnitario = d.UnitPrice
                        })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.PedidoId)
                    .ThenBy(r => r.ProductId)
                    .Take(8)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 45:
            {
                ViewBag.ReporteVentas = await Context.OrderDetails
                    .AsNoTracking()
                    .Join(Context.Products.AsNoTracking(),
                        d => d.ProductId,
                        p => p.ProductId,
                        (d, p) => new
                        {
                            p.ProductId,
                            p.ProductName,
                            d.Quantity
                        })
                    .GroupBy(x => new { x.ProductId, x.ProductName })
                    .Select(g => new ReporteVentaLinq
                    {
                        ProductId = g.Key.ProductId,
                        Producto = g.Key.ProductName,
                        Cantidad = g.Sum(x => (int)x.Quantity)
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Producto)
                    .ThenBy(r => r.ProductId)
                    .Take(5)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 46:
            {
                ViewBag.ReporteClientes = await Context.Orders
                    .AsNoTracking()
                    .Join(Context.Customers.AsNoTracking(),
                        o => o.CustomerId,
                        c => c.CustomerId,
                        (o, c) => new { c.CustomerId, c.CompanyName, o.OrderId })
                    .GroupBy(x => new { x.CustomerId, x.CompanyName })
                    .Select(g => new ReporteClienteLinq
                    {
                        ClienteId = g.Key.CustomerId,
                        Cliente = g.Key.CompanyName,
                        Cantidad = g.Count()
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Cliente)
                    .ThenBy(r => r.ClienteId)
                    .Take(5)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 47:
            {
                ViewBag.ReporteProductosJoin = await Context.Products
                    .AsNoTracking()
                    .Join(Context.Categories.AsNoTracking()
                            .Where(c => c.CategoryName == "Seafood"),
                        p => p.CategoryId,
                        c => (short?)c.CategoryId,
                        (p, c) => new
                        {
                            p.ProductId, p.ProductName, p.UnitPrice,
                            p.SupplierId, c.CategoryName
                        })
                    .Join(Context.Suppliers.AsNoTracking(),
                        x => x.SupplierId,
                        s => (short?)s.SupplierId,
                        (x, s) => new ReporteProductoLinq
                        {
                            ProductId = x.ProductId,
                            Producto = x.ProductName,
                            Categoria = x.CategoryName,
                            Proveedor = s.CompanyName,
                            Pais = s.Country,
                            Precio = x.UnitPrice
                        })
                    .OrderBy(r => r.Pais)
                    .ThenByDescending(r => r.Proveedor)
                    .ThenByDescending(r => r.Precio)
                    .ThenBy(r => r.ProductId)
                    .Take(7)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 48:
            {
                var pedidosRecientes = Context.Orders
                    .AsNoTracking()
                    .Where(o => o.OrderDate != null)
                    .OrderByDescending(o => o.OrderDate)
                    .ThenByDescending(o => o.OrderId)
                    .Take(3);

                ViewBag.ReporteVentas = await pedidosRecientes
                    .Join(Context.OrderDetails.AsNoTracking(),
                        o => o.OrderId,
                        d => d.OrderId,
                        (o, d) => new
                        {
                            o.OrderId, o.OrderDate, d.ProductId, d.Quantity
                        })
                    .Join(Context.Products.AsNoTracking(),
                        x => x.ProductId,
                        p => p.ProductId,
                        (x, p) => new ReporteVentaLinq
                        {
                            PedidoId = x.OrderId,
                            Fecha = x.OrderDate,
                            ProductId = p.ProductId,
                            Producto = p.ProductName,
                            Cantidad = (int)x.Quantity
                        })
                    .OrderByDescending(r => r.Fecha)
                    .ThenByDescending(r => r.PedidoId)
                    .ThenBy(r => r.Producto)
                    .ThenBy(r => r.ProductId)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 49:
            {
                ViewBag.ReporteClientes = await Context.Customers
                    .AsNoTracking()
                    .Join(Context.Orders.AsNoTracking(),
                        c => c.CustomerId,
                        o => o.CustomerId,
                        (c, o) => new { c.CustomerId, c.CompanyName, o.OrderId })
                    .Join(Context.OrderDetails.AsNoTracking(),
                        x => x.OrderId,
                        d => d.OrderId,
                        (x, d) => new { x.CustomerId, x.CompanyName, d.Quantity })
                    .GroupBy(x => new { x.CustomerId, x.CompanyName })
                    .Select(g => new ReporteClienteLinq
                    {
                        ClienteId = g.Key.CustomerId,
                        Cliente = g.Key.CompanyName,
                        Cantidad = g.Sum(x => (int)x.Quantity)
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Cliente)
                    .ThenBy(r => r.ClienteId)
                    .Take(5)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
            case 50:
            {
                var productoMasVendido = await Context.OrderDetails
                    .AsNoTracking()
                    .Join(Context.Products.AsNoTracking(),
                        d => d.ProductId,
                        p => p.ProductId,
                        (d, p) => new { p.ProductId, p.ProductName, d.Quantity })
                    .GroupBy(x => new { x.ProductId, x.ProductName })
                    .Select(g => new ReporteVentaLinq
                    {
                        ProductId = g.Key.ProductId,
                        Producto = g.Key.ProductName,
                        Cantidad = g.Sum(x => (int)x.Quantity)
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Producto)
                    .ThenBy(r => r.ProductId)
                    .FirstOrDefaultAsync();

                ViewBag.ProductoMasVendido = productoMasVendido;
                if (productoMasVendido is null)
                {
                    ViewBag.ReporteClientes = Array.Empty<ReporteClienteLinq>();
                    return View(Array.Empty<Product>());
                }

                ViewBag.ReporteClientes = await Context.Customers
                    .AsNoTracking()
                    .Join(Context.Orders.AsNoTracking(),
                        c => c.CustomerId,
                        o => o.CustomerId,
                        (c, o) => new { c.CustomerId, c.CompanyName, o.OrderId })
                    .Join(Context.OrderDetails.AsNoTracking()
                            .Where(d => d.ProductId == productoMasVendido.ProductId),
                        x => x.OrderId,
                        d => d.OrderId,
                        (x, d) => new { x.CustomerId, x.CompanyName, d.Quantity })
                    .GroupBy(x => new { x.CustomerId, x.CompanyName })
                    .Select(g => new ReporteClienteLinq
                    {
                        ClienteId = g.Key.CustomerId,
                        Cliente = g.Key.CompanyName,
                        ProductId = productoMasVendido.ProductId,
                        Producto = productoMasVendido.Producto,
                        Cantidad = g.Sum(x => (int)x.Quantity)
                    })
                    .OrderByDescending(r => r.Cantidad)
                    .ThenBy(r => r.Cliente)
                    .ThenBy(r => r.ClienteId)
                    .Take(1)
                    .ToListAsync();

                return View(Array.Empty<Product>());
            }
        }

        // El límite corresponde al enunciado, sin volver a paginar a cinco filas.
        return View(await productos.ToListAsync());
    }


    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id);
        return model is null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Create()
    {
        var model = new Product();
        await PopulateFormAsync(model);
        return View(model);
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Policy = "CommercialWrite")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Products.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Products.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Policy = "CommercialWrite")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(short id, [Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product model)
    {
        ViewBag.IsEdit = true;

        if (id != model.ProductId) return BadRequest();
        var existing = await Context.Products.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.ProductName = model.ProductName;
        existing.SupplierId = model.SupplierId;
        existing.CategoryId = model.CategoryId;
        existing.QuantityPerUnit = model.QuantityPerUnit;
        existing.UnitPrice = model.UnitPrice;
        existing.UnitsInStock = model.UnitsInStock;
        existing.UnitsOnOrder = model.UnitsOnOrder;
        existing.ReorderLevel = model.ReorderLevel;
        existing.Discontinued = model.Discontinued;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Policy = "CommercialWrite")]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.ProductId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Products.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(Product model)
    {
        if (model.CategoryId is not null && !await Context.Categories.AnyAsync(x => x.CategoryId == model.CategoryId))
            ModelState.AddModelError(nameof(model.CategoryId), "Selecciona un registro existente.");
        if (model.SupplierId is not null && !await Context.Suppliers.AnyAsync(x => x.SupplierId == model.SupplierId))
            ModelState.AddModelError(nameof(model.SupplierId), "Selecciona un registro existente.");
    }

    private async Task PopulateFormAsync(Product model)
    {
        ViewData["CategoryId"] = new SelectList(await Context.Categories.AsNoTracking()
            .Select(x => new { Id = x.CategoryId, Name = x.CategoryName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.CategoryId);
        ViewData["SupplierId"] = new SelectList(await Context.Suppliers.AsNoTracking()
            .Select(x => new { Id = x.SupplierId, Name = x.CompanyName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.SupplierId);
    }

    private async Task<bool> HasRelatedRecordsAsync(Product model)
        => await Context.OrderDetails.AnyAsync(x => x.ProductId == model.ProductId);
}
