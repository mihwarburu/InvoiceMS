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

    public string Description { get; set; } = string.Empty;

    public bool OriginalReceived { get; set; } = true;

    public string Discrepancies { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    // Read-only display fields
    public string InvoiceImagePath { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}