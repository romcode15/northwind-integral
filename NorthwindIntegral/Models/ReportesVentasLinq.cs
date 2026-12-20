namespace NorthwindIntegral.Models;

public sealed class ReportePedidoLinq
{
    public short PedidoId { get; init; }
    public DateOnly? Fecha { get; init; }
    public string? Cliente { get; init; }
    public string? Pais { get; init; }
    public string? Transportista { get; init; }
    public string? CiudadDestino { get; init; }
    public string? NombreEmpleado { get; init; }
    public string? ApellidoEmpleado { get; init; }
}

public sealed class ReporteVentaLinq
{
    public DateOnly? Fecha { get; init; }
    public short PedidoId { get; init; }
    public short ProductId { get; init; }
    public string Producto { get; init; } = string.Empty;
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
}
