namespace NorthwindIntegral.Models;

public sealed class ResumenLinq
{
    public string Nombre { get; init; } = string.Empty;
    public int Cantidad { get; init; }
    public int Unidades { get; init; }
    public decimal? PrecioPromedio { get; init; }
}
