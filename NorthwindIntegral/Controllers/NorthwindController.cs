using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Data;
using Npgsql;

namespace NorthwindIntegral.Controllers;

public abstract class NorthwindController(NorthwindContext context) : Controller
{
    protected readonly NorthwindContext Context = context;
    protected const int PageSize = 5;

    protected async Task<List<T>> PageAsync<T>(IQueryable<T> orderedQuery, int page)
    {
        var total = await orderedQuery.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = pages;
        ViewBag.TotalRecords = total;
        return await orderedQuery.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
    }

    protected async Task<bool> SaveFormAsync()
    {
        try
        {
            await Context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "El registro cambió o fue eliminado. Vuelve al listado y actualiza la página.");
            return false;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgres)
        {
            var message = postgres.SqlState switch
            {
                PostgresErrorCodes.ForeignKeyViolation => "La operación está restringida por registros relacionados. Revisa las relaciones seleccionadas.",
                PostgresErrorCodes.UniqueViolation => "Ya existe un registro con esa clave. Utiliza una combinación diferente.",
                PostgresErrorCodes.NotNullViolation => "Completa todos los campos obligatorios.",
                PostgresErrorCodes.StringDataRightTruncation => "Uno de los textos supera la longitud permitida.",
                PostgresErrorCodes.NumericValueOutOfRange => "Uno de los números supera el rango permitido.",
                PostgresErrorCodes.CheckViolation => "Los datos no cumplen las restricciones de la base de datos.",
                _ => null
            };
            if (message is null) throw;
            ModelState.AddModelError(string.Empty, message);
            return false;
        }
    }
}
