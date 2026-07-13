using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IWebHostEnvironment _env;

    public ProfileController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _env = env;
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
            FullName   = fullName,
            Email      = user.Email ?? string.Empty,
            AvatarPath = avatar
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

            var dir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(dir);

            // Remove any old avatar files for this user (all extensions)
            foreach (var old in Directory.GetFiles(dir, $"{user.Id}.*"))
                System.IO.File.Delete(old);

            var fileName = $"{user.Id}{ext}";
            var filePath = Path.Combine(dir, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write,
                FileShare.None, 4096, useAsync: true);
            await avatarFile.CopyToAsync(stream);
            await stream.FlushAsync();

            // Append version querystring so browsers fetch the new image immediately
            var version   = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var avatarUrl = $"/uploads/avatars/{fileName}?v={version}";

            var avatarClaim = claims.FirstOrDefault(c => c.Type == "avatar");
            if (avatarClaim != null)
                await _userManager.ReplaceClaimAsync(user, avatarClaim, new Claim("avatar", avatarUrl));
            else
                await _userManager.AddClaimAsync(user, new Claim("avatar", avatarUrl));

            model.AvatarPath = avatarUrl;
        }
        else
        {
            model.AvatarPath = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
        }

        // Refresh sign-in so updated claims take effect immediately
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}

public class ProfileViewModel
{
    public string  FullName          { get; set; } = string.Empty;
    public string  Email             { get; set; } = string.Empty;
    public string? CurrentPassword   { get; set; }
    public string? NewPassword       { get; set; }
    public string? ConfirmNewPassword{ get; set; }
    public string? AvatarPath        { get; set; }
}
