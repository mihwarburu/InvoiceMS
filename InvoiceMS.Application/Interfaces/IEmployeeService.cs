using InvoiceMS.Application.DTOs.Employee;

namespace InvoiceMS.Application.Interfaces;

public interface IEmployeeService
{
    Task<List<EmployeeDto>> GetAllAsync(string? search = null);
    Task<EmployeeDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateEmployeeDto dto);
    Task UpdateAsync(EditEmployeeDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task PaySalaryAsync(Guid id, DateTime paymentDate);
    Task<EmployeeDto?> GetByUserIdAsync(string userId);
}
