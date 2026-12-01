using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(OrderDetailMetadata))]
public partial class OrderDetail { }

public sealed class OrderDetailMetadata
{
    [Range(1, 32767, ErrorMessage = "Selecciona un registro válido.")]
    [Display(Name = "Pedido")]
    public short OrderId { get; set; }

    [Range(1, 32767, ErrorMessage = "Selecciona un registro válido.")]
    [Display(Name = "Producto")]
    public short ProductId { get; set; }

    [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Introduce un valor entre 0 y 99999999.99.")]
    [Display(Name = "Precio unitario")]
    public decimal UnitPrice { get; set; }

    [Range(1, 32767, ErrorMessage = "Introduce un entero entre 1 y 32767.")]
    [Display(Name = "Cantidad")]
    public short Quantity { get; set; }

    [Range(typeof(decimal), "0", "1", ErrorMessage = "El descuento debe estar entre 0 y 1.")]
    [Display(Name = "Descuento")]
    public decimal Discount { get; set; }

    [ValidateNever]
    public Order Order { get; set; } = null!;

    [ValidateNever]
    public Product Product { get; set; } = null!;

}
