using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Products")]
public class ProductsController(NorthwindContext context) : NorthwindController(context)
{
    private IQueryable<Product> Query() => Context.Products.Include(x => x.Category).Include(x => x.Supplier);

    public async Task<IActionResult> Index(int page = 1, int? ejercicio = null, string? search = null, short? category = null)
    {
        if (ejercicio.HasValue)
        {
            if (!ModulePermissions.Allows(User, "Reports")) return Forbid();
            return RedirectToAction("Linq", "Reports", new { ejercicio, page });
        }
        var query = Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(p => EF.Functions.ILike(p.ProductName, "%" + search + "%"));
        }
        if (category.HasValue) query = query.Where(p => p.CategoryId == category);
        ViewBag.Search = search;
        ViewBag.Category = category;
        ViewBag.Categories = await Context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();
        var products = await PageAsync(query.OrderBy(p => p.ProductName).ThenBy(p => p.ProductId), page);
        return View(ModulePermissions.Profile(User) == AppRoles.Customer ? "Catalog" : "Index", products);
    }

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id);
        return model is null ? NotFound() : View(ModulePermissions.Profile(User) == AppRoles.Customer ? "CatalogDetails" : "Details", model);
    }

    [ModulePermission("Products", ModuleOperation.Create)]
    public async Task<IActionResult> Create()
    {
        var model = new Product();
        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Products", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        Context.Products.Add(model);
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Products", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var model = await Context.Products.FindAsync(id.Value);
        if (model is null) return NotFound();
        ViewBag.IsEdit = true;

        await PopulateFormAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Products", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product model)
    {
        ViewBag.IsEdit = true;

        if (id != model.ProductId) return BadRequest();
        var existing = await Context.Products.FindAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid) { await PopulateFormAsync(model); return View(model); }
        existing.ProductName = model.ProductName;
        existing.SupplierId = model.SupplierId;
        existing.CategoryId = model.CategoryId;
        existing.QuantityPerUnit = model.QuantityPerUnit;
        existing.UnitPrice = model.UnitPrice;
        existing.UnitsInStock = model.UnitsInStock;
        existing.UnitsOnOrder = model.UnitsOnOrder;
        existing.ReorderLevel = model.ReorderLevel;
        existing.Discontinued = model.Discontinued;
        if (!await SaveFormAsync()) { await PopulateFormAsync(model); return View(model); }
        TempData["Success"] = "Registro actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Products", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var model = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Products", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var model = await Query().FirstOrDefaultAsync(x => x.ProductId == id);
        if (model is null) return NotFound();
        ViewBag.HasRelatedRecords = await HasRelatedRecordsAsync(model);
        if (ViewBag.HasRelatedRecords)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: existen registros relacionados.");
            return View("Delete", model);
        }
        Context.Products.Remove(model);
        if (!await SaveFormAsync()) return View("Delete", model);
        TempData["Success"] = "Registro eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateFormAsync(Product model)
    {
        if (model.CategoryId is not null && !await Context.Categories.AnyAsync(x => x.CategoryId == model.CategoryId))
            ModelState.AddModelError(nameof(model.CategoryId), "Selecciona un registro existente.");
        if (model.SupplierId is not null && !await Context.Suppliers.AnyAsync(x => x.SupplierId == model.SupplierId))
            ModelState.AddModelError(nameof(model.SupplierId), "Selecciona un registro existente.");
    }

    private async Task PopulateFormAsync(Product model)
    {
        ViewData["CategoryId"] = new SelectList(await Context.Categories.AsNoTracking()
            .Select(x => new { Id = x.CategoryId, Name = x.CategoryName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.CategoryId);
        ViewData["SupplierId"] = new SelectList(await Context.Suppliers.AsNoTracking()
            .Select(x => new { Id = x.SupplierId, Name = x.CompanyName }).OrderBy(x => x.Name).ToListAsync(), "Id", "Name", model.SupplierId);
    }

    private async Task<bool> HasRelatedRecordsAsync(Product model)
        => await Context.OrderDetails.AnyAsync(x => x.ProductId == model.ProductId);
}
