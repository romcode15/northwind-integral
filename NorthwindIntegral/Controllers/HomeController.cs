using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

public class HomeController(NorthwindContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.TotalCategories = await context.Categories.CountAsync();
        ViewBag.TotalProducts = await context.Products.CountAsync();
        ViewBag.TotalSuppliers = await context.Suppliers.CountAsync();
        ViewBag.TotalCustomers = await context.Customers.CountAsync();
        ViewBag.TotalOrders = await context.Orders.CountAsync();
        ViewBag.TotalOrderDetails = await context.OrderDetails.CountAsync();
        ViewBag.TotalShippers = await context.Shippers.CountAsync();
        ViewBag.TotalEmployees = await context.Employees.CountAsync();
        ViewBag.TotalEmployeeTerritories = await context.EmployeeTerritories.CountAsync();
        ViewBag.TotalTerritories = await context.Territories.CountAsync();
        ViewBag.TotalRegions = await context.Regions.CountAsync();
        ViewBag.TotalUsStates = await context.UsStates.CountAsync();
        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
