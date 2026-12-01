using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(ShipperMetadata))]
public partial class Shipper { }

public sealed class ShipperMetadata
{
    [Display(Name = "Transportista")]
    public short ShipperId { get; set; }

    [Required(ErrorMessage = "El campo empresa es obligatorio.")]
    [StringLength(40, ErrorMessage = "Este campo admite un máximo de 40 caracteres.")]
    [Display(Name = "Empresa")]
    public string CompanyName { get; set; } = null!;

    [StringLength(24, ErrorMessage = "Este campo admite un máximo de 24 caracteres.")]
    [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
    [Display(Name = "Teléfono")]
    public string? Phone { get; set; }

}
