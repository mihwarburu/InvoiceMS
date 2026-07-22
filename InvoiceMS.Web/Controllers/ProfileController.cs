using System.Security.Claims;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<IdentityUser>  _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IStorageService            _storage;
    private readonly IEmailOtpService           _emailOtp;
    private readonly IMemoryCache               _cache;
    private readonly AppDbContext               _db;

    public ProfileController(
        UserManager<IdentityUser>  userManager,
        SignInManager<IdentityUser> signInManager,
        IStorageService            storage,
        IEmailOtpService           emailOtp,
        IMemoryCache               cache,
        AppDbContext               db)
    {
        _userManager   = userManager;
        _signInManager = signInManager;
        _storage       = storage;
        _emailOtp      = emailOtp;
        _cache         = cache;
        _db            = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var claims   = await _userManager.GetClaimsAsync(user);
        var fullName = claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName)?.Value ?? string.Empty;
        var avatar   = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;

        return View(new ProfileViewModel
        {
            FullName    = fullName,
            Email       = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            AvatarPath  = avatar
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model, IFormFile? avatarFile)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var claims = await _userManager.GetClaimsAsync(user);

        // Full name
        var nameClaim = claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName);
        var newName   = model.FullName?.Trim() ?? string.Empty;
        if (nameClaim != null)
        {
            if (string.IsNullOrEmpty(newName))
                await _userManager.RemoveClaimAsync(user, nameClaim);
            else if (nameClaim.Value != newName)
                await _userManager.ReplaceClaimAsync(user, nameClaim, new Claim(ClaimTypes.GivenName, newName));
        }
        else if (!string.IsNullOrEmpty(newName))
        {
            await _userManager.AddClaimAsync(user, new Claim(ClaimTypes.GivenName, newName));
        }

        // Password change
        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                ModelState.AddModelError("CurrentPassword", "Current password is required to set a new password.");
                model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
                return View(model);
            }

            if (model.NewPassword != model.ConfirmNewPassword)
            {
                ModelState.AddModelError("ConfirmNewPassword", "Passwords do not match.");
                model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
                return View(model);
            }

            var pwResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!pwResult.Succeeded)
            {
                foreach (var err in pwResult.Errors)
                    ModelState.AddModelError("CurrentPassword", err.Description);
                model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
                return View(model);
            }
        }

        // Avatar upload
        if (avatarFile != null && avatarFile.Length > 0)
        {
            if (avatarFile.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("avatarFile", "Avatar must be under 5 MB.");
                model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
                return View(model);
            }

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
            {
                ModelState.AddModelError("avatarFile", "Only JPG, PNG, or WebP images are allowed.");
                model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
                return View(model);
            }

            var avatarUrl = await _storage.UploadAvatarAsync(user.Id, ext, avatarFile.OpenReadStream());

            var dbClaim = await _db.UserClaims
                .FirstOrDefaultAsync(c => c.UserId == user.Id && c.ClaimType == "avatar");
            if (dbClaim != null)
                dbClaim.ClaimValue = avatarUrl;
            else
                _db.UserClaims.Add(new IdentityUserClaim<string>
                    { UserId = user.Id, ClaimType = "avatar", ClaimValue = avatarUrl });
            await _db.SaveChangesAsync();

            model.AvatarPath = avatarUrl;
        }
        else
        {
            model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
        }

        // Re-fetch the user so RefreshSignInAsync reads the latest claims from DB
        var freshUser = await _userManager.FindByIdAsync(user.Id) ?? user;
        await _signInManager.RefreshSignInAsync(freshUser);

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ── Change Email ───────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult ChangeEmail() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeEmail(string newEmail)
    {
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        if (string.IsNullOrWhiteSpace(newEmail))
        {
            ViewBag.Error = isAr ? "البريد الإلكتروني مطلوب." : "Email is required.";
            return View();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (string.Equals(user.Email, newEmail.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Error = isAr ? "هذا هو بريدك الإلكتروني الحالي." : "This is already your current email.";
            return View();
        }

        var existing = await _userManager.FindByEmailAsync(newEmail.Trim());
        if (existing != null)
        {
            ViewBag.Error = isAr ? "هذا البريد الإلكتروني مستخدم بالفعل." : "This email is already in use.";
            return View();
        }

        var rateLimitKey = $"email_change_ratelimit:{user.Id}";
        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            ViewBag.Error = isAr ? "يرجى الانتظار قبل طلب رمز جديد." : "Please wait before requesting a new code.";
            return View();
        }

        _cache.Set(rateLimitKey, true,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        var token = Guid.NewGuid().ToString("N");
        _cache.Set($"pending_email_change:{token}",
            (UserId: user.Id, NewEmail: newEmail.Trim()),
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15) });

        await _emailOtp.GenerateAndSendAsync(newEmail.Trim());

        return RedirectToAction(nameof(VerifyEmailChange), new { token });
    }

    [HttpGet]
    public IActionResult VerifyEmailChange(string token)
    {
        if (!_cache.TryGetValue($"pending_email_change:{token}", out (string UserId, string NewEmail) pending))
            return RedirectToAction(nameof(ChangeEmail));

        ViewBag.Token    = token;
        ViewBag.NewEmail = pending.NewEmail;
        if (TempData["Error"]   is string err) ViewBag.Error   = err;
        if (TempData["Success"] is string suc) ViewBag.Success = suc;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmailChange(string token, string code)
    {
        var isAr    = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var cacheKey = $"pending_email_change:{token}";

        if (!_cache.TryGetValue(cacheKey, out (string UserId, string NewEmail) pending))
        {
            ViewBag.Error = isAr ? "انتهت الجلسة. يرجى المحاولة مرة أخرى." : "Session expired. Please try again.";
            ViewBag.Token = token;
            return View();
        }

        ViewBag.Token    = token;
        ViewBag.NewEmail = pending.NewEmail;

        if (string.IsNullOrWhiteSpace(code))
        {
            ViewBag.Error = isAr ? "الرمز مطلوب." : "Code is required.";
            return View();
        }

        var result = _emailOtp.Verify(pending.NewEmail, code.Trim());

        if (result == "max_attempts")
        {
            _cache.Remove(cacheKey);
            TempData["Error"] = isAr ? "محاولات كثيرة. يرجى البدء من جديد." : "Too many attempts. Please start over.";
            return RedirectToAction(nameof(ChangeEmail));
        }

        if (result != "valid")
        {
            ViewBag.Error = isAr ? "الرمز غير صحيح أو منتهي الصلاحية." : "Invalid or expired code.";
            return View();
        }

        _cache.Remove(cacheKey);

        var user = await _userManager.FindByIdAsync(pending.UserId);
        if (user == null) return Challenge();

        user.Email              = pending.NewEmail;
        user.UserName           = pending.NewEmail;
        user.NormalizedEmail    = pending.NewEmail.ToUpperInvariant();
        user.NormalizedUserName = pending.NewEmail.ToUpperInvariant();
        user.EmailConfirmed     = true;
        await _userManager.UpdateAsync(user);

        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = isAr ? "تم تحديث البريد الإلكتروني بنجاح." : "Email updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResendEmailChangeOtp(string token)
    {
        var isAr     = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var cacheKey = $"pending_email_change:{token}";

        if (!_cache.TryGetValue(cacheKey, out (string UserId, string NewEmail) pending))
            return RedirectToAction(nameof(ChangeEmail));

        var rateLimitKey = $"email_change_ratelimit:{pending.UserId}";
        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            TempData["Error"] = isAr ? "يرجى الانتظار قبل طلب رمز جديد." : "Please wait before requesting a new code.";
            return RedirectToAction(nameof(VerifyEmailChange), new { token });
        }

        _cache.Set(rateLimitKey, true,
            new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });

        _ = _emailOtp.GenerateAndSendAsync(pending.NewEmail);
        TempData["Success"] = isAr ? "تم إرسال رمز جديد." : "A new code has been sent.";
        return RedirectToAction(nameof(VerifyEmailChange), new { token });
    }
}

public class ProfileViewModel
{
    public string  FullName          { get; set; } = string.Empty;
    public string  Email             { get; set; } = string.Empty;
    public string  PhoneNumber       { get; set; } = string.Empty;
    public string? CurrentPassword   { get; set; }
    public string? NewPassword       { get; set; }
    public string? ConfirmNewPassword{ get; set; }
    public string? AvatarPath        { get; set; }
}
