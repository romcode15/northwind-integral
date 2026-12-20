using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Suppliers")]
public class SuppliersController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Supplier> Query() => Context.Suppliers;

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.SupplierId), page));

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.SupplierId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Suppliers", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Supplier();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Suppliers", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax,Homepage")] Supplier model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Suppliers.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Suppliers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Suppliers.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Suppliers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("SupplierId,CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax,Homepage")] Supplier model)
    {
        ViewBag.IsEdit = true;

        if (id != model.SupplierId) return BadRequest();
        var existing = await Context.Suppliers.FindAsync(id);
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
        existing.Homepage = model.Homepage;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Suppliers", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.SupplierId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Suppliers", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.SupplierId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Suppliers.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static Task ValidateFormAsync(Supplier model) => Task.CompletedTask;

    private static Task PopulateFormAsync(Supplier model) => Task.CompletedTask;

    private async Task<bool> HasRelatedRecordsAsync(Supplier model)
        => await Context.Products.AnyAsync(x => x.SupplierId == model.SupplierId);
}
