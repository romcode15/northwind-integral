using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Shippers")]
public class ShippersController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Shipper> Query() => Context.Shippers;

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.ShipperId), page));

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ShipperId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Shippers", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Shipper();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Shippers", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("CompanyName,Phone")] Shipper model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Shippers.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Shippers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Shippers.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Shippers", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("ShipperId,CompanyName,Phone")] Shipper model)
    {
        ViewBag.IsEdit = true;

        if (id != model.ShipperId) return BadRequest();
        var existing = await Context.Shippers.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.CompanyName = model.CompanyName;
        existing.Phone = model.Phone;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Shippers", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ShipperId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Shippers", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.ShipperId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Shippers.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static Task ValidateFormAsync(Shipper model) => Task.CompletedTask;

    private static Task PopulateFormAsync(Shipper model) => Task.CompletedTask;

    private async Task<bool> HasRelatedRecordsAsync(Shipper model)
        => await Context.Orders.AnyAsync(x => x.ShipVia == model.ShipperId);
}
