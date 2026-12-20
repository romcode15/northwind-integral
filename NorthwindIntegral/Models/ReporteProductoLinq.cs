namespace NorthwindIntegral.Models;

public sealed class ReporteProductoLinq
{
    public short ProductId { get; init; }
    public string Producto { get; init; } = string.Empty;
    public string? Categoria { get; init; }
    public string? Pais { get; init; }
    public string? Proveedor { get; init; }
    public string? Ciudad { get; init; }
    public string? CargoContacto { get; init; }
    public decimal? Precio { get; init; }
}
