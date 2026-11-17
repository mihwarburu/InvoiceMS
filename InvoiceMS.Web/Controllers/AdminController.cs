using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize(Roles = "Admin,SuperAdmin")]
public class AdminController : Controller
{
    private readonly UserManager<IdentityUser>  _userManager;
    private readonly RoleManager<IdentityRole>  _roleManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IStorageService            _storage;
    private readonly IAuditService              _audit;
    private readonly IPricingService            _pricing;
    private readonly ICustomerService           _customers;
    private readonly AppDbContext               _db;
    private readonly ISystemSettingsService     _sysSettings;

    public AdminController(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager,
        SignInManager<IdentityUser> signInManager, IStorageService storage, IAuditService audit,
        IPricingService pricing, ICustomerService customers, AppDbContext db,
        ISystemSettingsService sysSettings)
    {
        _userManager   = userManager;
        _roleManager   = roleManager;
        _signInManager = signInManager;
        _storage       = storage;
        _audit         = audit;
        _pricing       = pricing;
        _customers     = customers;
        _db            = db;
        _sysSettings   = sysSettings;
    }

    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users.ToListAsync();
        var models = new List<UserRowViewModel>();

        foreach (var u in users)
        {
            var claims = await _userManager.GetClaimsAsync(u);
            var fullName = claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName)?.Value ?? string.Empty;
            var avatar   = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
            var isPending    = claims.Any(c => c.Type == "registration_pending" && c.Value == "true");
            var isAdmin      = await _userManager.IsInRoleAsync(u, "Admin");
            var isSuperAdmin = await _userManager.IsInRoleAsync(u, "SuperAdmin");
            models.Add(new UserRowViewModel
            {
                Id                = u.Id,
                Email             = u.Email ?? string.Empty,
                FullName          = fullName,
                AvatarPath        = avatar,
                PhoneNumber       = u.PhoneNumber,
                IsAdmin           = isAdmin,
                IsSuperAdmin      = isSuperAdmin,
                IsActive          = u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow,
                IsPendingApproval = isPending,
            });
        }

        return View(models);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (isSuperAdmin && !User.IsInRole("SuperAdmin"))
        {
            TempData["Error"] = "Only a Super Admin can edit another Super Admin.";
            return RedirectToAction(nameof(Users));
        }

        var claims   = await _userManager.GetClaimsAsync(user);
        var fullName = claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName)?.Value ?? string.Empty;
        var avatar   = claims.FirstOrDefault(c => c.Type == "avatar")?.Value;
        var isAdmin  = await _userManager.IsInRoleAsync(user, "Admin");
        var selectedPermissions = claims
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value)
            .ToList();

        return View(new UserEditViewModel
        {
            Id                   = user.Id,
            Email                = user.Email ?? string.Empty,
            FullName             = fullName,
            PhoneNumber          = user.PhoneNumber,
            AvatarPath           = avatar,
            IsAdmin              = isAdmin,
            IsSuperAdmin         = isSuperAdmin,
            IsActive             = user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
            SelectedPermissions  = selectedPermissions,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserEditViewModel model, IFormFile? avatarFile)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null) return NotFound();

        var targetIsSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (targetIsSuperAdmin && !User.IsInRole("SuperAdmin"))
        {
            TempData["Error"] = "Only a Super Admin can edit another Super Admin.";
            return RedirectToAction(nameof(Users));
        }

        // Prevent editing own account via this page
        var currentUserId = _userManager.GetUserId(User);

        // Email
        if (user.Email != model.Email)
        {
            user.Email    = model.Email;
            user.UserName = model.Email;
            user.NormalizedEmail    = model.Email.ToUpperInvariant();
            user.NormalizedUserName = model.Email.ToUpperInvariant();
            await _userManager.UpdateAsync(user);
        }

        // Phone number (required for OTP 2FA)
        // Re-fetch to avoid stale ConcurrencyStamp if the email UpdateAsync above already ran.
        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            ModelState.AddModelError("PhoneNumber", "Phone number is required.");
            return View(model);
        }
        var newPhone = model.PhoneNumber.Trim();
        var freshForPhone = await _userManager.FindByIdAsync(user.Id) ?? user;
        if (freshForPhone.PhoneNumber != newPhone)
        {
            freshForPhone.PhoneNumber          = newPhone;
            freshForPhone.PhoneNumberConfirmed = true;
            var phoneResult = await _userManager.UpdateAsync(freshForPhone);
            if (phoneResult.Succeeded) user.PhoneNumber = newPhone;
        }

        // Full name claim
        var claims      = await _userManager.GetClaimsAsync(user);
        var nameClaim   = claims.FirstOrDefault(c => c.Type == ClaimTypes.GivenName);
        var newName     = model.FullName?.Trim() ?? string.Empty;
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

        // Password reset (optional)
        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            var token  = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("NewPassword",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return View(model);
            }
        }

        // Active / Inactive (don't lock out yourself)
        if (user.Id != currentUserId)
        {
            if (!model.IsActive)
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
            }
        }

        // Admin role (don't remove own admin)
        if (user.Id != currentUserId)
        {
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            if (model.IsAdmin && !isAdmin)
            {
                await _userManager.AddToRoleAsync(user, "Admin");
                // Auto-assign all permissions when promoting to Admin so the user keeps full access
                var existingClaims = await _userManager.GetClaimsAsync(user);
                var existingPerms  = existingClaims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToHashSet();
                foreach (var perm in Permissions.All().Where(p => !existingPerms.Contains(p)))
                    await _userManager.AddClaimAsync(user, new Claim(Permissions.ClaimType, perm));
            }
            else if (!model.IsAdmin && isAdmin)
                await _userManager.RemoveFromRoleAsync(user, "Admin");
        }

        // Avatar upload
        if (avatarFile != null && avatarFile.Length > 0)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
            if (allowed.Contains(ext) && avatarFile.Length <= 5 * 1024 * 1024)
            {
                var avatarUrl = await _storage.UploadAvatarAsync(user.Id, ext, avatarFile.OpenReadStream());

                var dbClaim = await _db.UserClaims
                    .FirstOrDefaultAsync(c => c.UserId == user.Id && c.ClaimType == "avatar");
                if (dbClaim != null)
                    dbClaim.ClaimValue = avatarUrl;
                else
                    _db.UserClaims.Add(new IdentityUserClaim<string>
                        { UserId = user.Id, ClaimType = "avatar", ClaimValue = avatarUrl });
                await _db.SaveChangesAsync();
            }
        }

        // Permissions (only for non-admin, non-self users)
        if (user.Id != currentUserId)
        {
            var allClaims      = await _userManager.GetClaimsAsync(user);
            var permClaims     = allClaims.Where(c => c.Type == Permissions.ClaimType).ToList();
            var selected       = model.SelectedPermissions ?? [];
            var validPerms     = Permissions.All().ToHashSet();

            // Remove all existing permission claims
            foreach (var pc in permClaims)
                await _userManager.RemoveClaimAsync(user, pc);

            // Add only the selected & valid ones
            foreach (var perm in selected.Where(p => validPerms.Contains(p)))
                await _userManager.AddClaimAsync(user, new Claim(Permissions.ClaimType, perm));

            // Invalidate the user's session so new permissions take effect on their next request
            await _userManager.UpdateSecurityStampAsync(user);
        }

        // If the admin just edited their own account, refresh the auth cookie so
        // the updated name/avatar claims appear immediately in the header and sidebar.
        if (user.Id == currentUserId)
        {
            var freshUser = await _userManager.FindByIdAsync(user.Id) ?? user;
            await _signInManager.RefreshSignInAsync(freshUser);
        }

        TempData["Success"] = "User updated successfully.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Impersonate(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(currentUserId) || id == currentUserId)
            return RedirectToAction(nameof(Users));

        var targetUser = await _userManager.FindByIdAsync(id);
        if (targetUser == null) return NotFound();

        if (await _userManager.IsInRoleAsync(targetUser, "SuperAdmin") && !User.IsInRole("SuperAdmin"))
        {
            TempData["Error"] = "Cannot impersonate a Super Admin.";
            return RedirectToAction(nameof(Users));
        }

        // Refuse to impersonate a locked-out account
        var isActive = targetUser.LockoutEnd == null || targetUser.LockoutEnd <= DateTimeOffset.UtcNow;
        if (!isActive)
        {
            TempData["Error"] = "Cannot impersonate an inactive account.";
            return RedirectToAction(nameof(Users));
        }

        var extra = new[] { new Claim("OriginalAdminId", currentUserId) };
        await _signInManager.SignInWithClaimsAsync(targetUser, isPersistent: false, extra);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId)
            return RedirectToAction(nameof(Users));

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (await _userManager.IsInRoleAsync(user, "SuperAdmin") && !User.IsInRole("SuperAdmin"))
        {
            TempData["Error"] = "Cannot change the status of a Super Admin.";
            return RedirectToAction(nameof(Users));
        }

        var isActive = user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow;
        if (isActive)
        {
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            // Remove pending registration flag if present
            var userClaims = await _userManager.GetClaimsAsync(user);
            var pendingClaim = userClaims.FirstOrDefault(c => c.Type == "registration_pending");
            if (pendingClaim != null)
            {
                await _userManager.RemoveClaimAsync(user, pendingClaim);

                // Assign default permissions (DailyReports only) on first approval
                var existingPerms = userClaims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToHashSet();
                if (existingPerms.Count == 0)
                {
                    var defaults = new[]
                    {
                        Permissions.DailyReports.View,
                        Permissions.DailyReports.Add,
                        Permissions.DailyReports.Edit,
                        Permissions.DailyReports.Delete,
                    };
                    foreach (var perm in defaults)
                        await _userManager.AddClaimAsync(user, new Claim(Permissions.ClaimType, perm));
                }
            }
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId)
            return RedirectToAction(nameof(Users));

        var user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            if (await _userManager.IsInRoleAsync(user, "SuperAdmin") && !User.IsInRole("SuperAdmin"))
            {
                TempData["Error"] = "Cannot delete a Super Admin.";
                return RedirectToAction(nameof(Users));
            }
            await _userManager.DeleteAsync(user);
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> Pricing()
    {
        var customers = await _customers.GetAllAsync();
        var prices    = await _pricing.GetAllAsync();
        var rows = customers.Select(c => new CustomerPricingRow
        {
            CustomerId            = c.Id,
            CustomerName          = c.Name,
            ThreeFourthsPrice     = prices.TryGetValue((c.Id, MaterialType.ThreeFourths),     out var p1) ? p1 : 0m,
            ThreeEighthsPrice     = prices.TryGetValue((c.Id, MaterialType.ThreeEighths),     out var p2) ? p2 : 0m,
            ThreeSixteenthsPrice  = prices.TryGetValue((c.Id, MaterialType.ThreeSixteenths),  out var p3) ? p3 : 0m,
        }).ToList();

        return View(new PricingDashboardViewModel { Rows = rows });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pricing(PricingDashboardViewModel model)
    {
        var entries = new List<(Guid, MaterialType, decimal)>();
        foreach (var row in model.Rows)
        {
            entries.Add((row.CustomerId, MaterialType.ThreeFourths,    row.ThreeFourthsPrice));
            entries.Add((row.CustomerId, MaterialType.ThreeEighths,    row.ThreeEighthsPrice));
            entries.Add((row.CustomerId, MaterialType.ThreeSixteenths, row.ThreeSixteenthsPrice));
        }
        await _pricing.SaveAllAsync(entries);
        TempData["Success"] = "Prices saved successfully.";
        return RedirectToAction(nameof(Pricing));
    }

    [HttpGet]
    public async Task<IActionResult> ActivityLog(
        string? userId, string? entityType, string? logAction,
        DateTime? from, DateTime? to, int take = 200, string? invoiceNumber = null)
    {
        if (logAction == "all") logAction = null;
        else logAction ??= "Updated";
        var logs = await _audit.GetLogsAsync(userId, entityType, from, to, take, invoiceNumber, logAction);

        var users = await _userManager.Users.ToListAsync();
        ViewBag.Users       = users;
        ViewBag.EntityTypes = new[] { "Invoice", "CashReceipt", "VendorPayment", "CarrierPayment", "Vendor", "Carrier", "Customer", "Vehicle" };
        ViewBag.Actions     = new[] { "Created", "Updated", "Deleted" };
        ViewBag.Filter = new ActivityLogFilter
        {
            UserId        = userId,
            EntityType    = entityType,
            Action        = logAction,
            From          = from,
            To            = to,
            Take          = take,
            InvoiceNumber = invoiceNumber
        };

        return View(logs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleLock([FromServices] InvoiceMS.Web.Services.SystemLockService lockService)
    {
        if (lockService.IsLocked)
            lockService.Unlock();
        else
            lockService.Lock();

        return RedirectToAction("Users");
    }

    public async Task<IActionResult> SystemSettings()
    {
        var dto = await _sysSettings.GetAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SystemSettings(InvoiceMS.Application.DTOs.SystemSettingsDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _sysSettings.SaveAsync(dto);
        TempData["Success"] = "Settings saved.";
        return RedirectToAction(nameof(SystemSettings));
    }

}

public class UserRowViewModel
{
    public string  Id                { get; set; } = string.Empty;
    public string  Email             { get; set; } = string.Empty;
    public string  FullName          { get; set; } = string.Empty;
    public string? AvatarPath        { get; set; }
    public string? PhoneNumber       { get; set; }
    public bool    IsAdmin           { get; set; }
    public bool    IsSuperAdmin      { get; set; }
    public bool    IsActive          { get; set; }
    public bool    IsPendingApproval { get; set; }
}

public class UserEditViewModel
{
    public string       Id                  { get; set; } = string.Empty;
    public string       Email               { get; set; } = string.Empty;
    public string?      FullName            { get; set; }
    public string?      PhoneNumber         { get; set; }
    public string?      NewPassword         { get; set; }
    public string?      AvatarPath          { get; set; }
    public bool         IsAdmin             { get; set; }
    public bool         IsSuperAdmin        { get; set; }
    public bool         IsActive            { get; set; }
    public List<string> SelectedPermissions { get; set; } = [];
}

public class ActivityLogFilter
{
    public string?   UserId        { get; set; }
    public string?   EntityType    { get; set; }
    public string?   Action        { get; set; }
    public DateTime? From          { get; set; }
    public DateTime? To            { get; set; }
    public int       Take          { get; set; } = 200;
    public string?   InvoiceNumber { get; set; }
}

public class PricingDashboardViewModel
{
    public List<CustomerPricingRow> Rows { get; set; } = [];
}

public class CustomerPricingRow
{
    public Guid   CustomerId           { get; set; }
    public string CustomerName         { get; set; } = string.Empty;
    public decimal ThreeFourthsPrice   { get; set; }
    public decimal ThreeEighthsPrice   { get; set; }
    public decimal ThreeSixteenthsPrice { get; set; }
}
