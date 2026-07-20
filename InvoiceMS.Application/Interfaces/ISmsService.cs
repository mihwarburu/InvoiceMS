namespace InvoiceMS.Application.Interfaces;

public interface ISmsService
{
    Task SendAsync(string phone, string message);
}
