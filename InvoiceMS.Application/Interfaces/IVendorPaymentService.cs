using InvoiceMS.Application.DTOs.VendorPayment;

namespace InvoiceMS.Application.Interfaces;

public interface IVendorPaymentService
{
    Task<List<VendorPaymentDto>> GetAllAsync();
    Task<List<VendorPaymentDto>> GetByVendorAsync(Guid vendorId);
    Task<VendorPaymentDto?> GetByIdAsync(Guid id);
    Task<VendorPaymentDto> CreateAsync(CreateVendorPaymentDto dto);
    Task DeleteAsync(Guid id);
}
