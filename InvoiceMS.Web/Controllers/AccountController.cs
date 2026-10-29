using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace InvoiceMS.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser>   _userManager;
    private readonly IOtpService                 _otp;
    private readonly IEmailOtpService            _emailOtp;
    private readonly IMemoryCache                _cache;

    private sealed record PendingAuth(string UserId, string Phone,      bool RememberMe, string ReturnUrl);
    private sealed record PendingEmailAuth(string UserId, string Email, bool RememberMe, string ReturnUrl);

    public AccountController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser>   userManager,
        IOtpService                 otp,
        IEmailOtpService            emailOtp,
        IMemoryCache                cache)
    {
        _signInManager = signInManager;
        _userManager   = userManager;
        _otp           = otp;
        _emailOtp      = emailOtp;
        _cache         = cache;
    }

    // ── Login ──────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        // Prevent bfcache so iOS never restores this page with a stale antiforgery token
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

        // Try exact match, then try the 05xxx ↔ 9665xxx variant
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
            ViewBag.Error     = "No account found with this phone number.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            var lockedClaims = await _userManager.GetClaimsAsync(user);
            var isPendingUser = lockedClaims.Any(c => c.Type == "registration_pending" && c.Value == "true");
            ViewBag.Error = isPendingUser
                ? (isAr ? "حسابك قيد المراجعة، يرجى انتظار موافقة المسؤول." : "Your account is awaiting administrator approval.")
                : (isAr ? "الحساب موقوف. يرجى التواصل مع المسؤول." : "Account is suspended. Please contact an administrator.");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // Rate-limit: one OTP per phone per 60 seconds
        var rateLimitKey = $"otp_ratelimit:{user.PhoneNumber}";
        if (_cache.TryGetValue(rateLimitKey, out string? existingToken)
            && _cache.TryGetValue($"pending_auth:{existingToken}", out _))
        {
            return RedirectToAction(nameof(VerifyOtp), new { token = existingToken });
        }
        _cache.Remove(rateLimitKey);

        // Send OTP and redirect to verification page
        var token   = Guid.NewGuid().ToString("N");
        var pending = new PendingAuth(user.Id, user.PhoneNumber!, false, string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);

        _cache.Set($"pending_auth:{token}", pending,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });

        _cache.Set(rateLimitKey, token,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        try
        {
            await _otp.GenerateAndSendAsync(user.PhoneNumber!);
        }
        catch (Exception ex)
        {
            // SMS delivery failed — the OTP code is still cached, so let the user
            // proceed to the verify page where they can request a resend.
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<AccountController>>();
            logger.LogError(ex, "Failed to send OTP SMS to {Phone}", user.PhoneNumber);
            TempData["Error"] = "Could not send SMS. Please use the resend button on the next page.";
        }

        return RedirectToAction(nameof(VerifyOtp), new { token });
    }

    // ── OTP Verification ───────────────────────────────────────────────────

    [HttpGet]
    public IActionResult VerifyOtp(string token)
    {
        // Prevent bfcache so the OTP page is never served stale
        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"]        = "no-cache";

        if (!_cache.TryGetValue($"pending_auth:{token}", out PendingAuth? _))
        {
            TempData["Error"] = "انتهت صلاحية الجلسة، يرجى المحاولة مجدداً. / Session expired. Please try again.";
            return RedirectToAction(nameof(Login));
        }

        ViewBag.Token = token;
        if (TempData["Error"]   is string err) ViewBag.Error   = err;
        if (TempData["Success"] is string suc) ViewBag.Success = suc;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(string token, string code)
    {
        var cacheKey = $"pending_auth:{token}";

        if (!_cache.TryGetValue(cacheKey, out PendingAuth? pending) || pending is null)
        {
            ViewBag.Error = "Session expired. Please log in again.";
            ViewBag.Token = token;
            return View();
        }

        if (string.IsNullOrWhiteSpace(code) || !_otp.Verify(pending.Phone, code))
        {
            ViewBag.Error = "Invalid or expired code. Please try again.";
            ViewBag.Token = token;
            return View();
        }

        _cache.Remove(cacheKey);

        var user = await _userManager.FindByIdAsync(pending.UserId);
        if (user is null)
            return RedirectToAction(nameof(Login));

        await _signInManager.SignInAsync(user, pending.RememberMe);

        var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        if (!isAdmin)
        {
            var userClaims = await _userManager.GetClaimsAsync(user);
            var perms = userClaims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToList();
            if (perms.Any(p => p.StartsWith("LoadingOrders.")) && !perms.Any(p => !p.StartsWith("LoadingOrders.")))
                return RedirectToAction("Index", "LoadingOrders");
        }

        return LocalRedirect(pending.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string token)
    {
        if (!_cache.TryGetValue($"pending_auth:{token}", out PendingAuth? pending) || pending is null)
            return RedirectToAction(nameof(Login));

        var isAr        = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var rateLimitKey = $"otp_ratelimit:{pending.Phone}";
        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            TempData["Error"] = isAr ? "يرجى الانتظار قبل طلب رمز جديد." : "Please wait before requesting a new code.";
            return RedirectToAction(nameof(VerifyOtp), new { token });
        }

        _cache.Set(rateLimitKey, true,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        try
        {
            await _otp.GenerateAndSendAsync(pending.Phone);
            TempData["Success"] = isAr ? "تم إرسال رمز جديد." : "A new code has been sent.";
        }
        catch
        {
            TempData["Error"] = isAr ? "فشل إرسال الرمز. يرجى المحاولة مرة أخرى." : "Failed to send code. Please try again.";
        }

        return RedirectToAction(nameof(VerifyOtp), new { token });
    }

    // ── Email OTP Login ────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult LoginWithEmail(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginWithEmail(string email, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            ViewBag.Error     = "Email address is required.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var normalized = email.Trim().ToLowerInvariant();
        var user       = await _userManager.FindByEmailAsync(normalized);

        if (user is null)
        {
            ViewBag.Error     = "No account found with this email address.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            ViewBag.Error     = "Account is locked. Please contact an administrator.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var rateLimitKey = $"email_otp_ratelimit:{normalized}";
        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            ViewBag.Error     = "A code was recently sent. Please wait 60 seconds before requesting a new one.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var token   = Guid.NewGuid().ToString("N");
        var pending = new PendingEmailAuth(user.Id, normalized, false, returnUrl ?? "/");

        _cache.Set($"pending_email_auth:{token}", pending,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });

        _cache.Set(rateLimitKey, true,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        try
        {
            await _emailOtp.GenerateAndSendAsync(normalized);
        }
        catch
        {
            _cache.Remove($"pending_email_auth:{token}");
            _cache.Remove(rateLimitKey);
            ViewBag.Error     = "Failed to send the code. Please check the email address and try again.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        return RedirectToAction(nameof(VerifyEmailOtp), new { token });
    }

    // ── Email OTP Verification ─────────────────────────────────────────────

    [HttpGet]
    public IActionResult VerifyEmailOtp(string token)
    {
        if (!_cache.TryGetValue($"pending_email_auth:{token}", out PendingEmailAuth? pending) || pending is null)
            return RedirectToAction(nameof(LoginWithEmail));

        ViewBag.Token = token;
        ViewBag.Email = pending.Email;
        if (TempData["Error"]   is string err) ViewBag.Error   = err;
        if (TempData["Success"] is string suc) ViewBag.Success = suc;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmailOtp(string token, string code)
    {
        var cacheKey = $"pending_email_auth:{token}";

        if (!_cache.TryGetValue(cacheKey, out PendingEmailAuth? pending) || pending is null)
        {
            ViewBag.Error = "Session expired. Please log in again.";
            ViewBag.Token = token;
            return View();
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            ViewBag.Error = "Code is required.";
            ViewBag.Token = token;
            ViewBag.Email = pending.Email;
            return View();
        }

        var result = _emailOtp.Verify(pending.Email, code.Trim());

        if (result == "max_attempts")
        {
            _cache.Remove(cacheKey);
            TempData["Error"] = "Too many incorrect attempts. Please request a new code.";
            return RedirectToAction(nameof(LoginWithEmail));
        }

        if (result != "valid")
        {
            ViewBag.Error = "Invalid or expired code. Please try again.";
            ViewBag.Token = token;
            ViewBag.Email = pending.Email;
            return View();
        }

        _cache.Remove(cacheKey);

        var user = await _userManager.FindByIdAsync(pending.UserId);
        if (user is null)
            return RedirectToAction(nameof(LoginWithEmail));

        var userClaims = await _userManager.GetClaimsAsync(user);
        if (userClaims.Any(c => c.Type == "registration_pending" && c.Value == "true"))
            return View("PendingApproval");

        await _signInManager.SignInAsync(user, pending.RememberMe);
        return LocalRedirect(pending.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendEmailOtp(string token)
    {
        if (!_cache.TryGetValue($"pending_email_auth:{token}", out PendingEmailAuth? pending) || pending is null)
            return RedirectToAction(nameof(LoginWithEmail));

        var isAr         = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var rateLimitKey = $"email_otp_ratelimit:{pending.Email}";

        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            TempData["Error"] = isAr ? "يرجى الانتظار قبل طلب رمز جديد." : "Please wait before requesting a new code.";
            return RedirectToAction(nameof(VerifyEmailOtp), new { token });
        }

        _cache.Set(rateLimitKey, true,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        try
        {
            await _emailOtp.GenerateAndSendAsync(pending.Email);
            TempData["Success"] = isAr ? "تم إرسال رمز جديد." : "A new code has been sent.";
        }
        catch
        {
            TempData["Error"] = isAr ? "فشل إرسال الرمز. يرجى المحاولة مرة أخرى." : "Failed to send code. Please try again.";
        }

        return RedirectToAction(nameof(VerifyEmailOtp), new { token });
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
            UserName              = email,
            Email                 = email,
            EmailConfirmed        = true,
            PhoneNumber           = phone,
            PhoneNumberConfirmed  = phone is not null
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

            var token   = Guid.NewGuid().ToString("N");
            var pending = new PendingEmailAuth(user.Id, email, false, "/");
            _cache.Set($"pending_email_auth:{token}", pending,
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15) });
            await _emailOtp.GenerateAndSendAsync(email);
            return RedirectToAction(nameof(VerifyEmailOtp), new { token });
        }

        ViewBag.Error = string.Join(" ", result.Errors.Select(e => e.Description));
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
