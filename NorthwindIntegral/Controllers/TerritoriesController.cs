using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Territories")]
public class TerritoriesController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Territory> Query() => Context.Territories.Include(x => x.Region);

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.TerritoryId), page));

    public async Task<IActionResult> Details(string? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.TerritoryId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Territories", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Territory();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Territories", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("TerritoryId,TerritoryDescription,RegionId")] Territory model)
    {
        await ValidateFormAsync(model);
        if (ModelState.IsValid && await Context.Territories.AnyAsync(x => x.TerritoryId == model.TerritoryId))
            ModelState.AddModelError(string.Empty, "Ya existe un registro con esa clave o combinación de claves.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Territories.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Territories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Territories.FindAsync(id);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Territories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(string id, [Bind("TerritoryId,TerritoryDescription,RegionId")] Territory model)
    {
        ViewBag.IsEdit = true;

        if (id != model.TerritoryId) return BadRequest();
        var existing = await Context.Territories.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.TerritoryDescription = model.TerritoryDescription;
        existing.RegionId = model.RegionId;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Territories", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.TerritoryId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Territories", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.TerritoryId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Territories.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(Territory model)
    {
        if (!await Context.Regions.AnyAsync(x => x.RegionId == model.RegionId))
            ModelState.AddModelError(nameof(model.RegionId), "Selecciona un registro existente.");
    }

    private async Task PopulateFormAsync(Territory model)
    {
        ViewData["RegionId"] = new SelectList(await Context.Regions.AsNoTracking()
            .Select(x => new { Id = x.RegionId, Name = x.RegionDescription }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.RegionId);
    }

    private async Task<bool> HasRelatedRecordsAsync(Territory model)
        => await Context.EmployeeTerritories.AnyAsync(x => x.TerritoryId == model.TerritoryId);
}
