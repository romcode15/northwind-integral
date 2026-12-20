using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("EmployeeTerritories")]
public class EmployeeTerritoriesController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<EmployeeTerritory> Query() => Context.EmployeeTerritories.Include(x => x.Employee).Include(x => x.Territory);

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.EmployeeId).ThenBy(x => x.TerritoryId), page));

    public async Task<IActionResult> Details([FromQuery] short? employeeId, [FromQuery] string? territoryId)
    {
        if (employeeId is null || territoryId is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.TerritoryId == territoryId);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("EmployeeTerritories", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new EmployeeTerritory();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("EmployeeTerritories", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("EmployeeId,TerritoryId")] EmployeeTerritory model)
    {
        await ValidateFormAsync(model);
        if (ModelState.IsValid && await Context.EmployeeTerritories.AnyAsync(x => x.EmployeeId == model.EmployeeId && x.TerritoryId == model.TerritoryId))
            ModelState.AddModelError(string.Empty, "Ya existe un registro con esa clave o combinación de claves.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.EmployeeTerritories.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("EmployeeTerritories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit([FromQuery] short? employeeId, [FromQuery] string? territoryId)
    {
        if (employeeId is null || territoryId is null) return NotFound();
        var model = await Context.EmployeeTerritories.FindAsync(employeeId.Value, territoryId);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;
        ViewBag.OriginalEmployeeId = employeeId;
        ViewBag.OriginalTerritoryId = territoryId;
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("EmployeeTerritories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit([FromQuery] short employeeId, [FromQuery] string territoryId, [Bind("EmployeeId,TerritoryId")] EmployeeTerritory model)
    {
        ViewBag.IsEdit = true;
        ViewBag.OriginalEmployeeId = employeeId;
        ViewBag.OriginalTerritoryId = territoryId;
        var existing = await Context.EmployeeTerritories.FindAsync(employeeId, territoryId);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        var sameKey = model.EmployeeId == employeeId && model.TerritoryId == territoryId;
        if (ModelState.IsValid && !sameKey && await Context.EmployeeTerritories.AnyAsync(x => x.EmployeeId == model.EmployeeId && x.TerritoryId == model.TerritoryId))
            ModelState.AddModelError(string.Empty, "La nueva combinación de claves ya existe.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        if (!sameKey)
        {
            // EF keys are immutable: replace the association atomically, preserving the real composite PK.
            await using var transaction = await Context.Database.BeginTransactionAsync();
            Context.EmployeeTerritories.Remove(existing);
            if (!await SaveFormAsync())
            {
                await transaction.RollbackAsync();
                await PopulateFormAsync(model);
                return View(model);
            }
            Context.EmployeeTerritories.Add(model);
            if (!await SaveFormAsync())
            {
                await transaction.RollbackAsync();
                await PopulateFormAsync(model);
                return View(model);
            }
            await transaction.CommitAsync();
        }
        else
        {
            if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("EmployeeTerritories", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete([FromQuery] short? employeeId, [FromQuery] string? territoryId)
    {
        if (employeeId is null || territoryId is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.TerritoryId == territoryId);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("EmployeeTerritories", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed([FromQuery] short employeeId, [FromQuery] string territoryId)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.TerritoryId == territoryId);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.EmployeeTerritories.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(EmployeeTerritory model)
    {
        if (!await Context.Employees.AnyAsync(x => x.EmployeeId == model.EmployeeId))
            ModelState.AddModelError(nameof(model.EmployeeId), "Selecciona un registro existente.");
        if (!await Context.Territories.AnyAsync(x => x.TerritoryId == model.TerritoryId))
            ModelState.AddModelError(nameof(model.TerritoryId), "Selecciona un registro existente.");
    }

    private async Task PopulateFormAsync(EmployeeTerritory model)
    {
        ViewData["EmployeeId"] = new SelectList(await Context.Employees.AsNoTracking()
            .Select(x => new { Id = x.EmployeeId, Name = x.FirstName + " " + x.LastName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.EmployeeId);
        ViewData["TerritoryId"] = new SelectList(await Context.Territories.AsNoTracking()
            .Select(x => new { Id = x.TerritoryId, Name = x.TerritoryDescription }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.TerritoryId);
    }

    private static Task<bool> HasRelatedRecordsAsync(EmployeeTerritory model) => Task.FromResult(false);
}
