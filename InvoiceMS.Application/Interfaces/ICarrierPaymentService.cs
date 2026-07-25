using InvoiceMS.Application.DTOs.CarrierPayment;

namespace InvoiceMS.Application.Interfaces;

public interface ICarrierPaymentService
{
    Task<List<CarrierPaymentDto>> GetAllAsync(int page = 0);
    Task<List<CarrierPaymentDto>> GetByCarrierAsync(Guid carrierId, int page = 0);
    Task<int>     CountAsync(Guid? carrierId = null);
    Task<decimal> SumAmountAsync(Guid? carrierId = null);
    Task<CarrierPaymentDto?> GetByIdAsync(Guid id);
    Task<CarrierPaymentDto> CreateAsync(CreateCarrierPaymentDto dto);
    Task DeleteAsync(Guid id);
}
