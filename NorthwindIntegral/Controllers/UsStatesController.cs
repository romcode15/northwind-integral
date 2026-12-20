using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("UsStates")]
public class UsStatesController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<UsState> Query() => Context.UsStates;

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.StateId), page));

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.StateId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("UsStates", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new UsState();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("UsStates", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("StateName,StateAbbr,StateRegion")] UsState model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.UsStates.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("UsStates", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.UsStates.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("UsStates", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("StateId,StateName,StateAbbr,StateRegion")] UsState model)
    {
        ViewBag.IsEdit = true;

        if (id != model.StateId) return BadRequest();
        var existing = await Context.UsStates.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.StateName = model.StateName;
        existing.StateAbbr = model.StateAbbr;
        existing.StateRegion = model.StateRegion;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("UsStates", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.StateId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("UsStates", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.StateId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.UsStates.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static Task ValidateFormAsync(UsState model) => Task.CompletedTask;

    private static Task PopulateFormAsync(UsState model) => Task.CompletedTask;

    private static Task<bool> HasRelatedRecordsAsync(UsState model) => Task.FromResult(false);
}
