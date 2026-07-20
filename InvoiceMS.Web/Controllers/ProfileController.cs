using System.Security.Claims;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<IdentityUser>  _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IStorageService            _storage;

    public ProfileController(
        UserManager<IdentityUser>  userManager,
        SignInManager<IdentityUser> signInManager,
        IStorageService            storage)
    {
        _userManager   = userManager;
        _signInManager = signInManager;
        _storage       = storage;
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

            var freshForAvatar  = await _userManager.FindByIdAsync(user.Id) ?? user;
            var avatarUrl       = await _storage.UploadAvatarAsync(user.Id, ext, avatarFile.OpenReadStream());
            var freshClaims     = await _userManager.GetClaimsAsync(freshForAvatar);
            var avatarClaim     = freshClaims.FirstOrDefault(c => c.Type == "avatar");
            if (avatarClaim != null)
                await _userManager.ReplaceClaimAsync(freshForAvatar, avatarClaim, new Claim("avatar", avatarUrl));
            else
                await _userManager.AddClaimAsync(freshForAvatar, new Claim("avatar", avatarUrl));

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
