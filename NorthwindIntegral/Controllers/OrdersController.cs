using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;
using NorthwindIntegral.Services;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Orders")]
public class OrdersController(NorthwindContext context, OrderNotificationService notifications) : NorthwindController(context)
{
    private IQueryable<Order> Query() => Context.Orders.Include(x => x.Customer).Include(x => x.Employee).Include(x => x.ShipViaNavigation);

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.OrderId), page));

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == id);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("Orders", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        ViewData["OperationId"] = Guid.NewGuid();
        var model = new Order();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Orders", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("CustomerId,EmployeeId,OrderDate,RequiredDate,ShippedDate,ShipVia,Freight,ShipName,ShipAddress,ShipCity,ShipRegion,ShipPostalCode,ShipCountry")] Order model, Guid operationId)
    {
        ViewData["OperationId"] = operationId;
        if (operationId == Guid.Empty)
            ModelState.AddModelError(string.Empty, "Vuelve a abrir el formulario para registrar el pedido.");
        var eventKey = "order.created:" + operationId.ToString("N");
        if (operationId != Guid.Empty && await Context.EmailNotifications.AnyAsync(n => n.EventKey == eventKey))
        {
            TempData["Success"] = "El pedido ya fue registrado. No se ha duplicado la operación.";
            return RedirectToAction(nameof(Index));
        }
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        await using var transaction = await Context.Database.BeginTransactionAsync();
        Context.Orders.Add(model);
        if (!await SaveFormAsync())
        {
            await transaction.RollbackAsync();
            await PopulateFormAsync(model);
            return View(model);
        }
        Context.EmailNotifications.Add(await notifications.CreateAsync(Context, model, operationId));
        if (!await SaveFormAsync())
        {
            await transaction.RollbackAsync();
            Context.ChangeTracker.Clear();
            if (await Context.EmailNotifications.AnyAsync(n => n.EventKey == eventKey))
            {
                TempData["Success"] = "El pedido ya fue registrado. No se ha duplicado la operación.";
                return RedirectToAction(nameof(Index));
            }
            await PopulateFormAsync(model);
            return View(model);
        }
        await transaction.CommitAsync();
        TempData["Success"] = $"Pedido {model.OrderId} registrado. La notificación quedó en cola para su envío automático.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Orders", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Orders.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Orders", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("OrderId,CustomerId,EmployeeId,OrderDate,RequiredDate,ShippedDate,ShipVia,Freight,ShipName,ShipAddress,ShipCity,ShipRegion,ShipPostalCode,ShipCountry")] Order model)
    {
        ViewBag.IsEdit = true;

        if (id != model.OrderId) return BadRequest();
        var existing = await Context.Orders.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.CustomerId = model.CustomerId;
        existing.EmployeeId = model.EmployeeId;
        existing.OrderDate = model.OrderDate;
        existing.RequiredDate = model.RequiredDate;
        existing.ShippedDate = model.ShippedDate;
        existing.ShipVia = model.ShipVia;
        existing.Freight = model.Freight;
        existing.ShipName = model.ShipName;
        existing.ShipAddress = model.ShipAddress;
        existing.ShipCity = model.ShipCity;
        existing.ShipRegion = model.ShipRegion;
        existing.ShipPostalCode = model.ShipPostalCode;
        existing.ShipCountry = model.ShipCountry;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Orders", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Orders", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.OrderId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Orders.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(Order model)
    {
        if (model.CustomerId is not null && !await Context.Customers.AnyAsync(x => x.CustomerId == model.CustomerId))
            ModelState.AddModelError(nameof(model.CustomerId), "Selecciona un registro existente.");
        if (model.EmployeeId is not null && !await Context.Employees.AnyAsync(x => x.EmployeeId == model.EmployeeId))
            ModelState.AddModelError(nameof(model.EmployeeId), "Selecciona un registro existente.");
        if (model.ShipVia is not null && !await Context.Shippers.AnyAsync(x => x.ShipperId == model.ShipVia))
            ModelState.AddModelError(nameof(model.ShipVia), "Selecciona un registro existente.");
        if (model.OrderDate is not null && model.RequiredDate < model.OrderDate)
            ModelState.AddModelError(nameof(model.RequiredDate), "La fecha requerida no puede ser anterior al pedido.");
        if (model.OrderDate is not null && model.ShippedDate < model.OrderDate)
            ModelState.AddModelError(nameof(model.ShippedDate), "El envío no puede ser anterior al pedido.");
    }

    private async Task PopulateFormAsync(Order model)
    {
        ViewData["CustomerId"] = new SelectList(await Context.Customers.AsNoTracking()
            .Select(x => new { Id = x.CustomerId, Name = x.CompanyName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.CustomerId);
        ViewData["EmployeeId"] = new SelectList(await Context.Employees.AsNoTracking()
            .Select(x => new { Id = x.EmployeeId, Name = x.FirstName + " " + x.LastName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.EmployeeId);
        ViewData["ShipVia"] = new SelectList(await Context.Shippers.AsNoTracking()
            .Select(x => new { Id = x.ShipperId, Name = x.CompanyName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.ShipVia);
    }

    private async Task<bool> HasRelatedRecordsAsync(Order model)
        => await Context.OrderDetails.AnyAsync(x => x.OrderId == model.OrderId);
}
