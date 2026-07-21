using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Matching;

public class MatchInvoiceDto
{
    public Guid InvoiceId { get; set; }

    [Required(ErrorMessage = "Invoice number is required")]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    public DateTime InvoiceDate { get; set; }

    [Required(ErrorMessage = "Total amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal TotalAmount { get; set; }

    public string? Description { get; set; }

    public bool OriginalReceived { get; set; } = true;

    public string? Discrepancies { get; set; }

    public string? Notes { get; set; }

    // Read-only display fields
    public string? InvoiceImagePath { get; set; }
    public string? VendorName { get; set; }
    public string? CarrierName { get; set; }
    public string? CustomerName { get; set; }
}