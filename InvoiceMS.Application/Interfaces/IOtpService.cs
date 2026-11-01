namespace InvoiceMS.Application.Interfaces;

public interface IOtpService
{
    string NormalizePhone(string phone);
    Task GenerateAndSendAsync(string phone, string? origin = null);
    bool Verify(string phone, string code);
    void Clear(string phone);
}
