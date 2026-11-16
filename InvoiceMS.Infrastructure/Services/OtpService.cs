using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class OtpService : IOtpService
{
    private readonly ISmsService         _sms;
    private readonly ILogger<OtpService> _logger;

    public OtpService(ISmsService sms, ILogger<OtpService> logger)
    {
        _sms    = sms;
        _logger = logger;
    }

    public string NormalizePhone(string phone)
    {
        phone = phone.Trim();
        if (phone.StartsWith("0"))
            return "966" + phone[1..];
        if (!phone.StartsWith("966"))
            return "966" + phone;
        return phone;
    }

    public async Task<string> GenerateAndSendAsync(string phone)
    {
        var normalized = NormalizePhone(phone);
        var code       = GenerateCode();

        _logger.LogInformation("OTP generated for {Phone}", normalized);

        await _sms.SendAsync(normalized, $"رمز التحقق: {code}\nInvoiceMS");

        return code;
    }

    private static string GenerateCode() =>
        System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10000).ToString("D4");
}
