using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Employees")]
public class EmployeesController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Employee> Query() => Context.Employees.Include(x => x.ReportsToNavigation);

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.EmployeeId), page));

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Employees", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Employee();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Employees", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("LastName,FirstName,Title,TitleOfCourtesy,BirthDate,HireDate,Address,City,Region,PostalCode,Country,HomePhone,Extension,Notes,ReportsTo,PhotoPath")] Employee model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Employees.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Employees", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Employees.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Employees", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("EmployeeId,LastName,FirstName,Title,TitleOfCourtesy,BirthDate,HireDate,Address,City,Region,PostalCode,Country,HomePhone,Extension,Notes,ReportsTo,PhotoPath")] Employee model)
    {
        ViewBag.IsEdit = true;

        if (id != model.EmployeeId) return BadRequest();
        var existing = await Context.Employees.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.LastName = model.LastName;
        existing.FirstName = model.FirstName;
        existing.Title = model.Title;
        existing.TitleOfCourtesy = model.TitleOfCourtesy;
        existing.BirthDate = model.BirthDate;
        existing.HireDate = model.HireDate;
        existing.Address = model.Address;
        existing.City = model.City;
        existing.Region = model.Region;
        existing.PostalCode = model.PostalCode;
        existing.Country = model.Country;
        existing.HomePhone = model.HomePhone;
        existing.Extension = model.Extension;
        existing.Notes = model.Notes;
        existing.ReportsTo = model.ReportsTo;
        existing.PhotoPath = model.PhotoPath;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Employees", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Employees", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.EmployeeId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Employees.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(Employee model)
    {
        if (model.ReportsTo is not null && !await Context.Employees.AnyAsync(x => x.EmployeeId == model.ReportsTo))
            ModelState.AddModelError(nameof(model.ReportsTo), "Selecciona un registro existente.");
        if (model.BirthDate > DateOnly.FromDateTime(DateTime.UtcNow))
            ModelState.AddModelError(nameof(model.BirthDate), "La fecha de nacimiento no puede estar en el futuro.");
        if (model.BirthDate is not null && model.HireDate < model.BirthDate)
            ModelState.AddModelError(nameof(model.HireDate), "La contratación no puede ser anterior al nacimiento.");
        var supervisor = model.ReportsTo;
        var visited = new HashSet<short>();
        while (supervisor is not null)
        {
            if (supervisor == model.EmployeeId || !visited.Add(supervisor.Value))
            {
                ModelState.AddModelError(nameof(model.ReportsTo), "El supervisor seleccionado crea un ciclo en la jerarquía.");
                break;
            }
            supervisor = await Context.Employees.AsNoTracking().Where(x => x.EmployeeId == supervisor)
                .Select(x => x.ReportsTo).FirstOrDefaultAsync();
        }
    }

    private async Task PopulateFormAsync(Employee model)
    {
        ViewData["ReportsTo"] = new SelectList(await Context.Employees.AsNoTracking()
            .Select(x => new { Id = x.EmployeeId, Name = x.FirstName + " " + x.LastName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.ReportsTo);
    }

    private async Task<bool> HasRelatedRecordsAsync(Employee model)
        => await Context.Orders.AnyAsync(x => x.EmployeeId == model.EmployeeId) ||
            await Context.Employees.AnyAsync(x => x.ReportsTo == model.EmployeeId) ||
            await Context.EmployeeTerritories.AnyAsync(x => x.EmployeeId == model.EmployeeId);
}
