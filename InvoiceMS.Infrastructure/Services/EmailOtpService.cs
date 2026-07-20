using InvoiceMS.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Infrastructure.Services;

public class EmailOtpService : IEmailOtpService
{
    private const int TtlMinutes       = 10;
    private const int MaxAttempts      = 5;
    private const int UsedGraceSeconds = 30;

    private sealed record OtpEntry(string Code, int Attempts, bool Used = false);

    private readonly IMemoryCache         _cache;
    private readonly IEmailSender         _email;
    private readonly ILogger<EmailOtpService> _logger;

    public EmailOtpService(IMemoryCache cache, IEmailSender email, ILogger<EmailOtpService> logger)
    {
        _cache  = cache;
        _email  = email;
        _logger = logger;
    }

    public async Task GenerateAndSendAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var code       = GenerateCode();

        _cache.Set($"email_otp:{normalized}", new OtpEntry(code, 0),
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(TtlMinutes) });

        _logger.LogInformation("Email OTP generated for {Email}", normalized);

        var subject = "رمز التحقق — Invoice MS";
        var body    = $"""
            <div dir="rtl" style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:32px;
                                  background:#f9fafb;border-radius:12px;border:1px solid #e5e7eb">
              <h2 style="color:#1e40af;margin:0 0 16px">رمز التحقق الخاص بك</h2>
              <p style="color:#374151;margin:0 0 24px">استخدم الرمز أدناه لتسجيل الدخول. صالح لمدة {TtlMinutes} دقائق.</p>
              <div style="font-size:36px;font-weight:700;letter-spacing:10px;color:#111827;
                          background:#fff;border:2px dashed #d1d5db;border-radius:8px;
                          padding:16px;text-align:center">{code}</div>
              <p style="color:#6b7280;font-size:12px;margin-top:24px">إذا لم تطلب هذا الرمز، يرجى تجاهل هذا البريد.</p>
            </div>
            """;

        await _email.SendAsync(normalized, subject, body);
    }

    public string Verify(string email, string code)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var key        = $"email_otp:{normalized}";

        if (!_cache.TryGetValue(key, out OtpEntry? entry) || entry is null)
            return "expired";

        // Duplicate-request grace: accept the same code if already consumed.
        if (entry.Used)
            return CryptoEquals(entry.Code, code) ? "valid" : "invalid";

        if (entry.Attempts >= MaxAttempts)
        {
            _cache.Remove(key);
            return "max_attempts";
        }

        // Increment before comparing — prevents timing-based enumeration.
        _cache.Set(key, entry with { Attempts = entry.Attempts + 1 },
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(TtlMinutes) });

        if (!CryptoEquals(entry.Code, code))
            return "invalid";

        // Mark used for the grace window instead of deleting immediately.
        _cache.Set(key, entry with { Used = true },
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(UsedGraceSeconds) });

        return "valid";
    }

    public void Clear(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        _cache.Remove($"email_otp:{normalized}");
    }

    private static string GenerateCode() =>
        System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private static bool CryptoEquals(string a, string b) =>
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(a),
            System.Text.Encoding.UTF8.GetBytes(b));
}
