using InvoiceMS.Application.DTOs.Employee;

namespace InvoiceMS.Application.Interfaces;

public interface IEmployeeAdvanceService
{
    Task<List<EmployeeAdvanceDto>> GetByEmployeeAsync(Guid employeeId);
    Task<Guid> CreateAsync(CreateEmployeeAdvanceDto dto);
    Task DeleteAsync(Guid id);
}
