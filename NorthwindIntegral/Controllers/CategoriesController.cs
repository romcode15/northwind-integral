using NorthwindIntegral.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using NorthwindIntegral.Models;
using Npgsql;

namespace NorthwindIntegral.Controllers;

[ModulePermission("Categories")]
public class CategoriesController(NorthwindContext context) : Controller
{
    private readonly NorthwindContext _context = context;
    private const int PageSize = 5;

    // Pagination is applied to IQueryable before executing the SQL query.
    public async Task<IActionResult> Index(int page = 1)
    {
        var totalRecords = await _context.Categories.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var categories = await _context.Categories.AsNoTracking()
            .OrderBy(c => c.CategoryId)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalRecords = totalRecords;
        return View(categories);
    }

    public async Task<IActionResult> Details(short? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id);
        return category is null ? NotFound() : View(category);
    }

    [ModulePermission("Categories", ModuleOperation.Create)]
    public IActionResult Create() => View(new Category());

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Categories", ModuleOperation.Create)]
    public async Task<IActionResult> Create([Bind("CategoryName,Description")] Category category)
    {
        if (!ModelState.IsValid) return View(category);
        category.CategoryName = category.CategoryName.Trim();
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Categoría creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Categories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.FindAsync(id.Value);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ModulePermission("Categories", ModuleOperation.Edit)]
    public async Task<IActionResult> Edit(short id, [Bind("CategoryId,CategoryName,Description")] Category form)
    {
        if (id != form.CategoryId) return NotFound();
        if (!ModelState.IsValid) return View(form);
        var category = await _context.Categories.FindAsync(id);
        if (category is null) return NotFound();
        // Preserve the existing binary Picture and bind only editable fields.
        category.CategoryName = form.CategoryName.Trim();
        category.Description = form.Description;
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == id)) return NotFound();
            throw;
        }
        TempData["Success"] = "Categoría actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [ModulePermission("Categories", ModuleOperation.Delete)]
    public async Task<IActionResult> Delete(short? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id);
        if (category is null) return NotFound();
        ViewBag.RelatedProducts = await _context.Products.CountAsync(p => p.CategoryId == id);
        return View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [ModulePermission("Categories", ModuleOperation.Delete)]
    public async Task<IActionResult> DeleteConfirmed(short id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null) return NotFound();
        ViewBag.RelatedProducts = await _context.Products.CountAsync(p => p.CategoryId == id);
        if (ViewBag.RelatedProducts > 0)
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: hay productos relacionados con esta categoría.");
            return View("Delete", category);
        }
        _context.Categories.Remove(category);
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            ModelState.AddModelError(string.Empty, "No se puede eliminar: hay registros relacionados con esta categoría.");
            return View("Delete", category);
        }
        TempData["Success"] = "Categoría eliminada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
