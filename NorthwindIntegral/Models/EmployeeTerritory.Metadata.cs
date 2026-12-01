using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(EmployeeTerritoryMetadata))]
public partial class EmployeeTerritory { }

public sealed class EmployeeTerritoryMetadata
{
    [Range(1, 32767, ErrorMessage = "Selecciona un registro válido.")]
    [Display(Name = "Empleado")]
    public short EmployeeId { get; set; }

    [Required(ErrorMessage = "El campo código de territorio es obligatorio.")]
    [StringLength(20, ErrorMessage = "Este campo admite un máximo de 20 caracteres.")]
    [Display(Name = "Código de territorio")]
    public string TerritoryId { get; set; } = null!;

    [ValidateNever]
    public Employee Employee { get; set; } = null!;

    [ValidateNever]
    public Territory Territory { get; set; } = null!;

}
