using System.ComponentModel.DataAnnotations;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.FixedAssets;

public class SaveFixedAssetDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal PurchasePrice { get; set; }

    [Required]
    public DateTime PurchaseDate { get; set; }

    [Required]
    public FixedAssetCategory Category { get; set; }

    public Guid? CreditAccountId { get; set; }
}
