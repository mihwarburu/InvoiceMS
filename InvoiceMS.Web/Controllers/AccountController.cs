using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser>  _signInManager;
    private readonly UserManager<IdentityUser>    _userManager;
    private readonly IOtpService                  _otp;
    private readonly IMemoryCache                 _cache;
    private readonly IDataProtectionProvider      _dp;

    private const string CookieName    = "_otp_pending";
    private const string ProtectorName = "PendingOtpAuth";

    public AccountController(
        SignInManager<IdentityUser>  signInManager,
        UserManager<IdentityUser>    userManager,
        IOtpService                  otp,
        IMemoryCache                 cache,
        IDataProtectionProvider      dp)
    {
        _signInManager = signInManager;
        _userManager   = userManager;
        _otp           = otp;
        _cache         = cache;
        _dp            = dp;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    // Cookie payload: "{userId}|{phone}|{returnUrl}|{otpCode}|{expiryUtcTicks}|{failedAttempts}"
    // The OTP code is embedded in the encrypted cookie so it survives app restarts.
    // failedAttempts is incremented on each wrong guess; login is cancelled after 5.
    private void WritePendingCookie(string userId, string phone, string returnUrl, string otpCode,
        DateTimeOffset? expiresAt = null, int failedAttempts = 0)
    {
        var exp     = expiresAt ?? DateTimeOffset.UtcNow.AddMinutes(10);
        var payload = $"{userId}|{phone}|{returnUrl}|{otpCode}|{exp.UtcTicks}|{failedAttempts}";
        var value   = _dp.CreateProtector(ProtectorName).Protect(payload);
        Response.Cookies.Append(CookieName, value, new CookieOptions
        {
            HttpOnly  = true,
            Secure    = Request.IsHttps,
            SameSite  = SameSiteMode.Lax,
            Expires   = exp
        });
    }

    private bool TryReadPendingCookie(
        out string userId, out string phone, out string returnUrl,
        out string otpCode, out DateTimeOffset codeExpiry, out int failedAttempts)
    {
        userId = phone = returnUrl = otpCode = "";
        codeExpiry     = DateTimeOffset.MinValue;
        failedAttempts = 0;
        var raw = Request.Cookies[CookieName];
        if (string.IsNullOrEmpty(raw)) return false;
        try
        {
            var parts = _dp.CreateProtector(ProtectorName).Unprotect(raw).Split('|');
            if (parts.Length < 3) return false;
            userId    = parts[0];
            phone     = parts[1];
            returnUrl = parts[2];
            otpCode   = parts.Length >= 4 ? parts[3] : "";
            codeExpiry = parts.Length >= 5 && long.TryParse(parts[4], out var ticks)
                ? new DateTimeOffset(ticks, TimeSpan.Zero)
                : DateTimeOffset.UtcNow.AddMinutes(15);
            failedAttempts = parts.Length >= 6 && int.TryParse(parts[5], out var fa) ? fa : 0;
            return true;
        }
        catch { return false; }
    }

    // Overload used by GET/ResendOtp where we only need to know a valid session exists
    private bool TryReadPendingCookie(out string userId, out string phone, out string returnUrl)
    {
        var ok = TryReadPendingCookie(out userId, out phone, out returnUrl, out _, out _, out _);
        return ok;
    }

    // ── Login ──────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"]        = "no-cache";

        if (TempData["Error"] is string err) ViewBag.Error = err;
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string phone, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            ViewBag.Error     = "Phone number is required.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var input = phone.Trim();

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == input);
        if (user == null)
        {
            string alt;
            if (input.StartsWith("0"))
                alt = "966" + input[1..];
            else if (input.StartsWith("966"))
                alt = "0" + input[3..];
            else
                alt = input;
            user = await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == alt);
        }

        if (user == null)
        {
            // Generic message — avoids confirming whether a phone number is registered
            ViewBag.Error     = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar")
                ? "إذا كان الرقم مسجلاً، سيتم إرسال رمز التحقق."
                : "If this number is registered, a verification code will be sent.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            var isAr2       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            var lkClaims    = await _userManager.GetClaimsAsync(user);
            var isPending   = lkClaims.Any(c => c.Type == "registration_pending" && c.Value == "true");
            ViewBag.Error   = isPending
                ? (isAr2 ? "حسابك قيد المراجعة، يرجى انتظار موافقة المسؤول." : "Your account is awaiting administrator approval.")
                : (isAr2 ? "الحساب موقوف. يرجى التواصل مع المسؤول." : "Account is suspended. Please contact an administrator.");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // Only send a new OTP if the 60-second rate-limit window has passed
        var rateLimitKey = $"otp_ratelimit:{user.PhoneNumber}";
        string otpCode   = "";
        if (!_cache.TryGetValue(rateLimitKey, out string? cachedCode) || string.IsNullOrEmpty(cachedCode))
        {
            try
            {
                otpCode = await _otp.GenerateAndSendAsync(user.PhoneNumber!);
                _cache.Set(rateLimitKey, otpCode,
                    new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });
            }
            catch (Exception ex)
            {
                var logger = HttpContext.RequestServices.GetRequiredService<ILogger<AccountController>>();
                logger.LogError(ex, "Failed to send OTP SMS to {Phone}", user.PhoneNumber);
                TempData["Error"] = "Could not send SMS. Please use the resend button on the next page.";
            }
        }
        else
        {
            // Within the 60-second window: reuse the existing code so the user's SMS is still valid
            otpCode = cachedCode;
        }

        // Store the OTP code inside the encrypted cookie — this way verification works
        // even if the app restarts or requests hit a different instance.
        WritePendingCookie(user.Id, user.PhoneNumber!, returnUrl ?? "/", otpCode);

        return RedirectToAction(nameof(VerifyOtp));
    }

    // ── OTP Verification ───────────────────────────────────────────────────

    [HttpGet]
    public IActionResult VerifyOtp()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"]        = "no-cache";

        if (!TryReadPendingCookie(out _, out _, out _))
        {
            TempData["Error"] = "انتهت صلاحية الجلسة، يرجى المحاولة مجدداً. / Session expired. Please try again.";
            return RedirectToAction(nameof(Login));
        }

        if (TempData["Error"]   is string err) ViewBag.Error   = err;
        if (TempData["Success"] is string suc) ViewBag.Success = suc;
        return View();
    }

    private const int MaxOtpAttempts = 5;

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(string code)
    {
        if (!TryReadPendingCookie(out var userId, out var phone, out var returnUrl,
                                  out var storedCode, out var codeExpiry, out var failedAttempts))
        {
            TempData["Error"] = "Session expired. Please log in again.";
            return RedirectToAction(nameof(Login));
        }

        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        if (DateTimeOffset.UtcNow > codeExpiry)
        {
            Response.Cookies.Delete(CookieName);
            TempData["Error"] = isAr
                ? "انتهت صلاحية الرمز. يرجى تسجيل الدخول مجدداً."
                : "Code expired. Please log in again.";
            return RedirectToAction(nameof(Login));
        }

        var enteredCode = code?.Trim() ?? "";
        var codeMatch   = !string.IsNullOrEmpty(storedCode)
                       && !string.IsNullOrWhiteSpace(enteredCode)
                       && enteredCode == storedCode;

        if (!codeMatch)
        {
            failedAttempts++;
            if (failedAttempts >= MaxOtpAttempts)
            {
                Response.Cookies.Delete(CookieName);
                TempData["Error"] = isAr
                    ? "تم تجاوز الحد الأقصى للمحاولات. يرجى تسجيل الدخول مجدداً."
                    : "Too many failed attempts. Please log in again.";
                return RedirectToAction(nameof(Login));
            }
            // Rewrite cookie with incremented counter, preserving the original expiry
            WritePendingCookie(userId, phone, returnUrl, storedCode, codeExpiry, failedAttempts);
            var remaining = MaxOtpAttempts - failedAttempts;
            TempData["Error"] = isAr
                ? $"الرمز غير صحيح. {remaining} محاولات متبقية."
                : $"Invalid code. {remaining} attempt(s) remaining.";
            return RedirectToAction(nameof(VerifyOtp));
        }

        // Clear session cookie
        Response.Cookies.Delete(CookieName);

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return RedirectToAction(nameof(Login));

        await _signInManager.SignInAsync(user, isPersistent: false);

        var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        if (!isAdmin)
        {
            var userClaims = await _userManager.GetClaimsAsync(user);
            var perms = userClaims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToList();
            if (perms.Any(p => p.StartsWith("LoadingOrders.")) && !perms.Any(p => !p.StartsWith("LoadingOrders.")))
                return RedirectToAction("Index", "LoadingOrders");
        }

        return LocalRedirect(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp()
    {
        if (!TryReadPendingCookie(out var userId, out var phone, out var returnUrl))
            return RedirectToAction(nameof(Login));

        var isAr         = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var rateLimitKey = $"otp_ratelimit:{phone}";

        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            TempData["Error"] = isAr ? "يرجى الانتظار قبل طلب رمز جديد." : "Please wait before requesting a new code.";
            return RedirectToAction(nameof(VerifyOtp));
        }

        try
        {
            var newCode = await _otp.GenerateAndSendAsync(phone);
            _cache.Set(rateLimitKey, newCode,
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

            // Rewrite the cookie with the new code so verification works across restarts
            WritePendingCookie(userId, phone, returnUrl, newCode);

            TempData["Success"] = isAr ? "تم إرسال رمز جديد." : "A new code has been sent.";
        }
        catch
        {
            TempData["Error"] = isAr ? "فشل إرسال الرمز. يرجى المحاولة مرة أخرى." : "Failed to send code. Please try again.";
        }

        return RedirectToAction(nameof(VerifyOtp));
    }

    // ── Register ───────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string email, string password, string confirmPassword,
        string? fullName, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirmPassword))
        {
            ViewBag.Error = "All fields are required.";
            return View();
        }

        if (password != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match.";
            return View();
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            ViewBag.Error = "Phone number is required.";
            return View();
        }

        var phone = phoneNumber.Trim();

        var user = new IdentityUser
        {
            UserName             = email,
            Email                = email,
            EmailConfirmed       = true,
            PhoneNumber          = phone,
            PhoneNumberConfirmed = phone is not null
        };

        var result = await _userManager.CreateAsync(user, password);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
                await _userManager.AddClaimAsync(user, new Claim(ClaimTypes.GivenName, fullName.Trim()));

            await _userManager.AddToRoleAsync(user, "User");

            // Lock account until an admin approves the registration
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await _userManager.AddClaimAsync(user, new Claim("registration_pending", "true"));

            return View("PendingApproval");
        }

        // Log details server-side; show only a generic message to prevent email/phone enumeration
        var logger2 = HttpContext.RequestServices.GetRequiredService<ILogger<AccountController>>();
        logger2.LogWarning("Registration failed for {Email}: {Errors}", email,
            string.Join("; ", result.Errors.Select(e => e.Description)));
        ViewBag.Error = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar")
            ? "لم يتمكن النظام من إتمام التسجيل. يرجى مراجعة البيانات والمحاولة مجدداً."
            : "Registration could not be completed. Please check your details and try again.";
        return View();
    }

    // ── Impersonation / Logout ─────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopImpersonation()
    {
        var adminId = User.FindFirstValue("OriginalAdminId");
        if (string.IsNullOrEmpty(adminId))
            return RedirectToAction("Index", "Home");

        var adminUser = await _userManager.FindByIdAsync(adminId);
        if (adminUser == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        await _signInManager.SignOutAsync();
        await _signInManager.SignInAsync(adminUser, isPersistent: false);
        return RedirectToAction("Users", "Admin");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }
}
