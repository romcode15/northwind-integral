using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Customers")]
public class CustomersController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Customer> Query() => Context.Customers;

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.CustomerId), page));

    public async Task<IActionResult> Details(string? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Customers", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Customer();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Customers", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("CustomerId,CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax")] Customer model)
    {
        await ValidateFormAsync(model);
        if (ModelState.IsValid && await Context.Customers.AnyAsync(x => x.CustomerId == model.CustomerId))
            ModelState.AddModelError(string.Empty, "Ya existe un registro con esa clave o combinación de claves.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Customers.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Customers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Customers.FindAsync(id);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Customers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(string id, [Bind("CustomerId,CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax")] Customer model)
    {
        ViewBag.IsEdit = true;

        if (id != model.CustomerId) return BadRequest();
        var existing = await Context.Customers.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.CompanyName = model.CompanyName;
        existing.ContactName = model.ContactName;
        existing.ContactTitle = model.ContactTitle;
        existing.Address = model.Address;
        existing.City = model.City;
        existing.Region = model.Region;
        existing.PostalCode = model.PostalCode;
        existing.Country = model.Country;
        existing.Phone = model.Phone;
        existing.Fax = model.Fax;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Customers", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Customers", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.CustomerId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Customers.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static Task ValidateFormAsync(Customer model) => Task.CompletedTask;

    private static Task PopulateFormAsync(Customer model) => Task.CompletedTask;

    private async Task<bool> HasRelatedRecordsAsync(Customer model)
        => await Context.Orders.AnyAsync(x => x.CustomerId == model.CustomerId);
}
