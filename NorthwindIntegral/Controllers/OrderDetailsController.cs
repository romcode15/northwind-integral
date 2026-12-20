using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("OrderDetails")]
public class OrderDetailsController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<OrderDetail> Query() => Context.OrderDetails.Include(x => x.Order).Include(x => x.Product);

    public async Task<IActionResult> Index(int page = 1)
        => View(await PageAsync(Query().AsNoTracking().OrderBy(x => x.OrderId).ThenBy(x => x.ProductId), page));

    public async Task<IActionResult> Details([FromQuery] short? orderId, [FromQuery] short? productId)
    {
        if (orderId is null || productId is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == orderId && x.ProductId == productId);
        return model is null ? NotFound() : View(model);
    }

    [ModulePermission("OrderDetails", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new OrderDetail();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("OrderDetails", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("OrderId,ProductId,UnitPrice,Quantity,Discount")] OrderDetail model)
    {
        await ValidateFormAsync(model);
        if (ModelState.IsValid && await Context.OrderDetails.AnyAsync(x => x.OrderId == model.OrderId && x.ProductId == model.ProductId))
            ModelState.AddModelError(string.Empty, "Ya existe un registro con esa clave o combinación de claves.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.OrderDetails.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("OrderDetails", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit([FromQuery] short? orderId, [FromQuery] short? productId)
    {
        if (orderId is null || productId is null) return NotFound();
        var model = await Context.OrderDetails.FindAsync(orderId.Value, productId.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;
        ViewBag.OriginalOrderId = orderId;
        ViewBag.OriginalProductId = productId;
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("OrderDetails", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit([FromQuery] short orderId, [FromQuery] short productId, [Bind("OrderId,ProductId,UnitPrice,Quantity,Discount")] OrderDetail model)
    {
        ViewBag.IsEdit = true;
        ViewBag.OriginalOrderId = orderId;
        ViewBag.OriginalProductId = productId;
        var existing = await Context.OrderDetails.FindAsync(orderId, productId);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        var sameKey = model.OrderId == orderId && model.ProductId == productId;
        if (ModelState.IsValid && !sameKey && await Context.OrderDetails.AnyAsync(x => x.OrderId == model.OrderId && x.ProductId == model.ProductId))
            ModelState.AddModelError(string.Empty, "La nueva combinación de claves ya existe.");
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        if (!sameKey)
        {
            // EF keys are immutable: replace the association atomically, preserving the real composite PK.
            await using var transaction = await Context.Database.BeginTransactionAsync();
            Context.OrderDetails.Remove(existing);
            if (!await SaveFormAsync())
            {
                await transaction.RollbackAsync();
                await PopulateFormAsync(model);
                return View(model);
            }
            Context.OrderDetails.Add(model);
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
            existing.UnitPrice = model.UnitPrice;
            existing.Quantity = model.Quantity;
            existing.Discount = model.Discount;
            if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("OrderDetails", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete([FromQuery] short? orderId, [FromQuery] short? productId)
    {
        if (orderId is null || productId is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == orderId && x.ProductId == productId);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("OrderDetails", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed([FromQuery] short orderId, [FromQuery] short productId)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.OrderId == orderId && x.ProductId == productId);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.OrderDetails.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(OrderDetail model)
    {
        if (!await Context.Orders.AnyAsync(x => x.OrderId == model.OrderId))
            ModelState.AddModelError(nameof(model.OrderId), "Selecciona un registro existente.");
        if (!await Context.Products.AnyAsync(x => x.ProductId == model.ProductId))
            ModelState.AddModelError(nameof(model.ProductId), "Selecciona un registro existente.");
    }

    private async Task PopulateFormAsync(OrderDetail model)
    {
        ViewData["OrderId"] = new SelectList(await Context.Orders.AsNoTracking()
            .Select(x => new { Id = x.OrderId, Name = "Pedido #" + x.OrderId + (x.Customer == null ? "" : " · " + x.Customer.CompanyName) }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.OrderId);
        ViewData["ProductId"] = new SelectList(await Context.Products.AsNoTracking()
            .Select(x => new { Id = x.ProductId, Name = x.ProductName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.ProductId);
    }

    private static Task<bool> HasRelatedRecordsAsync(OrderDetail model) => Task.FromResult(false);
}
