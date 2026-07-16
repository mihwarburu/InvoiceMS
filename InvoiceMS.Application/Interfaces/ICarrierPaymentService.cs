using InvoiceMS.Application.DTOs.CarrierPayment;

namespace InvoiceMS.Application.Interfaces;

public interface ICarrierPaymentService
{
    Task<List<CarrierPaymentDto>> GetAllAsync();
    Task<List<CarrierPaymentDto>> GetByCarrierAsync(Guid carrierId);
    Task<CarrierPaymentDto?> GetByIdAsync(Guid id);
    Task<CarrierPaymentDto> CreateAsync(CreateCarrierPaymentDto dto);
    Task DeleteAsync(Guid id);
}
