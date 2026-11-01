using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class OtpService : IOtpService
{
    private readonly IMemoryCache _cache;
    private readonly ISmsService  _sms;
    private readonly ILogger<OtpService> _logger;

    private sealed record OtpEntry(string Code, int Attempts);

    public OtpService(IMemoryCache cache, ISmsService sms, ILogger<OtpService> logger)
    {
        _cache  = cache;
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

    public async Task GenerateAndSendAsync(string phone, string? origin = null)
    {
        var normalized = NormalizePhone(phone);
        var code       = GenerateCode();

        _cache.Set($"otp:{normalized}", new OtpEntry(code, 0),
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15) });

        _logger.LogInformation("OTP generated for {Phone}", normalized);

        if (!string.IsNullOrEmpty(origin))
        {
            try
            {
                // Web OTP API requires the last line to be "@<origin> #<code>"
                await _sms.SendAsync(normalized, $"رمز التحقق: {code}\n@{origin} #{code}");
                return;
            }
            catch (InvalidOperationException)
            {
                _logger.LogWarning("SMS with Web OTP suffix rejected for {Phone}; retrying without it", normalized);
            }
        }

        await _sms.SendAsync(normalized, $"رمز التحقق: {code}\nInvoiceMS");
    }

    public bool Verify(string phone, string code)
    {
        var normalized = NormalizePhone(phone);
        var key        = $"otp:{normalized}";

        if (!_cache.TryGetValue(key, out OtpEntry? entry) || entry is null)
            return false;

        // Too many wrong attempts — invalidate
        if (entry.Attempts >= 5)
        {
            _cache.Remove(key);
            return false;
        }

        if (entry.Code != code.Trim())
        {
            _cache.Set(key, entry with { Attempts = entry.Attempts + 1 },
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15) });
            return false;
        }

        _cache.Remove(key);
        return true;
    }

    public void Clear(string phone)
    {
        var normalized = NormalizePhone(phone);
        _cache.Remove($"otp:{normalized}");
    }

    private static string GenerateCode() =>
        System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10000).ToString("D4");
}
