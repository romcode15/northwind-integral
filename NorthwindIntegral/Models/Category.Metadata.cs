using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(CategoryMetadata))]
public partial class Category { }

public sealed class CategoryMetadata
{
    [Display(Name = "Código")]
    public short CategoryId { get; set; }

    [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
    [StringLength(15, ErrorMessage = "El nombre admite un máximo de 15 caracteres.")]
    [Display(Name = "Nombre")]
    public string CategoryName { get; set; } = string.Empty;

    [Display(Name = "Descripción")]
    public string? Description { get; set; }
}
