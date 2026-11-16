namespace InvoiceMS.Application.Interfaces;

public interface IOtpService
{
    string NormalizePhone(string phone);
    /// <summary>Generates a code, sends it via SMS, and returns the plaintext code.</summary>
    Task<string> GenerateAndSendAsync(string phone);
}
