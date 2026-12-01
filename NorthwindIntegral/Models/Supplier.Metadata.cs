using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(SupplierMetadata))]
public partial class Supplier { }

public sealed class SupplierMetadata
{
    [Display(Name = "Proveedor")]
    public short SupplierId { get; set; }

    [Required(ErrorMessage = "El campo empresa es obligatorio.")]
    [StringLength(40, ErrorMessage = "Este campo admite un máximo de 40 caracteres.")]
    [Display(Name = "Empresa")]
    public string CompanyName { get; set; } = null!;

    [StringLength(30, ErrorMessage = "Este campo admite un máximo de 30 caracteres.")]
    [Display(Name = "Contacto")]
    public string? ContactName { get; set; }

    [StringLength(30, ErrorMessage = "Este campo admite un máximo de 30 caracteres.")]
    [Display(Name = "Cargo del contacto")]
    public string? ContactTitle { get; set; }

    [StringLength(60, ErrorMessage = "Este campo admite un máximo de 60 caracteres.")]
    [Display(Name = "Dirección")]
    public string? Address { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "Ciudad")]
    public string? City { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "Provincia o región")]
    public string? Region { get; set; }

    [StringLength(10, ErrorMessage = "Este campo admite un máximo de 10 caracteres.")]
    [Display(Name = "Código postal")]
    public string? PostalCode { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "País")]
    public string? Country { get; set; }

    [StringLength(24, ErrorMessage = "Este campo admite un máximo de 24 caracteres.")]
    [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
    [Display(Name = "Teléfono")]
    public string? Phone { get; set; }

    [StringLength(24, ErrorMessage = "Este campo admite un máximo de 24 caracteres.")]
    [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
    [Display(Name = "Fax")]
    public string? Fax { get; set; }

    [Display(Name = "Sitio web")]
    public string? Homepage { get; set; }

}
