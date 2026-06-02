using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Customer;

public class EditCustomerDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string TaxId { get; set; } = string.Empty;

    public string ContactInfo { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}