using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(RegionMetadata))]
public partial class Region { }

public sealed class RegionMetadata
{
    [Display(Name = "Región")]
    public short RegionId { get; set; }

    [Required(ErrorMessage = "El campo nombre de la región es obligatorio.")]
    [StringLength(60, ErrorMessage = "Este campo admite un máximo de 60 caracteres.")]
    [Display(Name = "Nombre de la región")]
    public string RegionDescription { get; set; } = null!;

}
