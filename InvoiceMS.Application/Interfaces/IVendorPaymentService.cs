using InvoiceMS.Application.DTOs.VendorPayment;

namespace InvoiceMS.Application.Interfaces;

public interface IVendorPaymentService
{
    Task<List<VendorPaymentDto>> GetAllAsync(int page = 0);
    Task<List<VendorPaymentDto>> GetByVendorAsync(Guid vendorId, int page = 0);
    Task<int>     CountAsync(Guid? vendorId = null);
    Task<decimal> SumAmountAsync(Guid? vendorId = null);
    Task<VendorPaymentDto?> GetByIdAsync(Guid id);
    Task<VendorPaymentDto> CreateAsync(CreateVendorPaymentDto dto);
    Task UpdateAsync(Guid id, CreateVendorPaymentDto dto);
    Task DeleteAsync(Guid id);
}
