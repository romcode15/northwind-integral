using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;
using NorthwindIntegral.Security;

namespace NorthwindIntegral.Controllers;

public class HomeController(NorthwindContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var modules = new List<DashboardModule>();
        foreach (var module in ModulePermissions.Modules.Where(m => m.Business && ModulePermissions.Allows(User, m.Key)))
        {
            var count = module.Key switch
            {
                "Categories" => await context.Categories.CountAsync(),
                "Products" => await context.Products.CountAsync(),
                "Suppliers" => await context.Suppliers.CountAsync(),
                "Customers" => await context.Customers.CountAsync(),
                "Orders" => await context.Orders.CountAsync(),
                "OrderDetails" => await context.OrderDetails.CountAsync(),
                "Shippers" => await context.Shippers.CountAsync(),
                "Employees" => await context.Employees.CountAsync(),
                "EmployeeTerritories" => await context.EmployeeTerritories.CountAsync(),
                "Territories" => await context.Territories.CountAsync(),
                "Regions" => await context.Regions.CountAsync(),
                "UsStates" => await context.UsStates.CountAsync(),
                _ => 0
            };
            modules.Add(new(module, count));
        }
        return View(new DashboardPage(ModulePermissions.Profile(User), modules));
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
