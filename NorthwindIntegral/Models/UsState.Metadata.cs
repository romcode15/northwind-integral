using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(UsStateMetadata))]
public partial class UsState { }

public sealed class UsStateMetadata
{
    [Display(Name = "Código")]
    public short StateId { get; set; }

    [StringLength(100, ErrorMessage = "Este campo admite un máximo de 100 caracteres.")]
    [Display(Name = "Nombre del estado")]
    public string? StateName { get; set; }

    [StringLength(2, ErrorMessage = "Este campo admite un máximo de 2 caracteres.")]
    [Display(Name = "Abreviatura")]
    public string? StateAbbr { get; set; }

    [StringLength(50, ErrorMessage = "Este campo admite un máximo de 50 caracteres.")]
    [Display(Name = "Región")]
    public string? StateRegion { get; set; }

}
