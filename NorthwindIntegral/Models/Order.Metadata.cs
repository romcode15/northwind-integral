using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NorthwindIntegral.Models;

[ModelMetadataType(typeof(OrderMetadata))]
public partial class Order { }

public sealed class OrderMetadata
{
    [Display(Name = "Pedido")]
    public short OrderId { get; set; }

    [StringLength(5, ErrorMessage = "Este campo admite un máximo de 5 caracteres.")]
    [Display(Name = "Código de cliente")]
    public string? CustomerId { get; set; }

    [Display(Name = "Empleado")]
    public short? EmployeeId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha del pedido")]
    public DateOnly? OrderDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha requerida")]
    public DateOnly? RequiredDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de envío")]
    public DateOnly? ShippedDate { get; set; }

    [Display(Name = "Transportista")]
    public short? ShipVia { get; set; }

    [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Introduce un valor entre 0 y 99999999.99.")]
    [Display(Name = "Flete")]
    public decimal? Freight { get; set; }

    [StringLength(40, ErrorMessage = "Este campo admite un máximo de 40 caracteres.")]
    [Display(Name = "Destinatario")]
    public string? ShipName { get; set; }

    [StringLength(60, ErrorMessage = "Este campo admite un máximo de 60 caracteres.")]
    [Display(Name = "Dirección de envío")]
    public string? ShipAddress { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "Ciudad de envío")]
    public string? ShipCity { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "Provincia o región de envío")]
    public string? ShipRegion { get; set; }

    [StringLength(10, ErrorMessage = "Este campo admite un máximo de 10 caracteres.")]
    [Display(Name = "Código postal de envío")]
    public string? ShipPostalCode { get; set; }

    [StringLength(15, ErrorMessage = "Este campo admite un máximo de 15 caracteres.")]
    [Display(Name = "País de envío")]
    public string? ShipCountry { get; set; }

}
