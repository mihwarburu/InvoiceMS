namespace InvoiceMS.Application.Interfaces;

public interface IEmailOtpService
{
    Task GenerateAndSendAsync(string email);

    /// <returns>"valid" | "invalid" | "expired" | "max_attempts"</returns>
    string Verify(string email, string code);

    void Clear(string email);
}
