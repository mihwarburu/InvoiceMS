using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class CustomerMaterialPrice
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public MaterialType MaterialType { get; set; }
    public decimal SalePrice { get; set; }
}
