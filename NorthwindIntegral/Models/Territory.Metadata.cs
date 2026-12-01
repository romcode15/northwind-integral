using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(TerritoryMetadata))]
public partial class Territory { }

public sealed class TerritoryMetadata
{
    [Required(ErrorMessage = "El campo código de territorio es obligatorio.")]
    [StringLength(20, ErrorMessage = "Este campo admite un máximo de 20 caracteres.")]
    [Display(Name = "Código de territorio")]
    public string TerritoryId { get; set; } = null!;

    [Required(ErrorMessage = "El campo nombre del territorio es obligatorio.")]
    [StringLength(60, ErrorMessage = "Este campo admite un máximo de 60 caracteres.")]
    [Display(Name = "Nombre del territorio")]
    public string TerritoryDescription { get; set; } = null!;

    [Range(1, 32767, ErrorMessage = "Selecciona un registro válido.")]
    [Display(Name = "Región")]
    public short RegionId { get; set; }

    [ValidateNever]
    public Region Region { get; set; } = null!;

}
