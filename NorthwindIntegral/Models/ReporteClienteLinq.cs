namespace NorthwindIntegral.Models;

public sealed class ReporteClienteLinq
{
    public string ClienteId { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public int Cantidad { get; init; }
    public short ProductId { get; init; }
    public string? Producto { get; init; }
}
