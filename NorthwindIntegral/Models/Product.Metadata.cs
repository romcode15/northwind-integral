using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(ProductMetadata))]
public partial class Product { }

public sealed class ProductMetadata
{
    [Display(Name = "Producto")]
    public short ProductId { get; set; }

    [Required(ErrorMessage = "El campo nombre del producto es obligatorio.")]
    [StringLength(40, ErrorMessage = "Este campo admite un máximo de 40 caracteres.")]
    [Display(Name = "Nombre del producto")]
    public string ProductName { get; set; } = null!;

    [Display(Name = "Proveedor")]
    public short? SupplierId { get; set; }

    [Display(Name = "Categoría")]
    public short? CategoryId { get; set; }

    [StringLength(20, ErrorMessage = "Este campo admite un máximo de 20 caracteres.")]
    [Display(Name = "Presentación")]
    public string? QuantityPerUnit { get; set; }

    [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Introduce un valor entre 0 y 99999999.99.")]
    [Display(Name = "Precio unitario")]
    public decimal? UnitPrice { get; set; }

    [Range(0, 32767, ErrorMessage = "Introduce un entero entre 0 y 32767.")]
    [Display(Name = "Unidades en stock")]
    public short? UnitsInStock { get; set; }

    [Range(0, 32767, ErrorMessage = "Introduce un entero entre 0 y 32767.")]
    [Display(Name = "Unidades en pedido")]
    public short? UnitsOnOrder { get; set; }

    [Range(0, 32767, ErrorMessage = "Introduce un entero entre 0 y 32767.")]
    [Display(Name = "Nivel de reposición")]
    public short? ReorderLevel { get; set; }

    [Display(Name = "Descontinuado")]
    public bool Discontinued { get; set; }

}
