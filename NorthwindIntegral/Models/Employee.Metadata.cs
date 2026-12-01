using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(EmployeeMetadata))]
public partial class Employee { }

public sealed class EmployeeMetadata
{
    [Display(Name = "Empleado")]
    public short EmployeeId { get; set; }

    [Required(ErrorMessage = "El campo apellidos es obligatorio.")]
    [StringLength(20, ErrorMessage = "Este campo admite un máximo de 20 caracteres.")]
    [Display(Name = "Apellidos")]
    public string LastName { get; set; } = null!;

    [Required(ErrorMessage = "El campo nombres es obligatorio.")]
    [StringLength(10, ErrorMessage = "Este campo admite un máximo de 10 caracteres.")]
    [Display(Name = "Nombres")]
    public string FirstName { get; set; } = null!;

    [StringLength(30, ErrorMessage = "Este campo admite un máximo de 30 caracteres.")]
    [Display(Name = "Cargo")]
    public string? Title { get; set; }

    [StringLength(25, ErrorMessage = "Este campo admite un máximo de 25 caracteres.")]
    [Display(Name = "Tratamiento")]
    public string? TitleOfCourtesy { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de nacimiento")]
    public DateOnly? BirthDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de contratación")]
    public DateOnly? HireDate { get; set; }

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
    public string? HomePhone { get; set; }

    [StringLength(4, ErrorMessage = "Este campo admite un máximo de 4 caracteres.")]
    [Display(Name = "Extensión")]
    public string? Extension { get; set; }

    [Display(Name = "Notas")]
    public string? Notes { get; set; }

    [Display(Name = "Supervisor")]
    public short? ReportsTo { get; set; }

    [StringLength(255, ErrorMessage = "Este campo admite un máximo de 255 caracteres.")]
    [Display(Name = "Referencia de fotografía")]
    public string? PhotoPath { get; set; }

}
