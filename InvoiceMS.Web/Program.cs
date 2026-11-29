using InvoiceMS.Application.Interfaces;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Infrastructure.Services;
using InvoiceMS.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// Register bundled Arabic fonts with QuestPDF so they work on Linux/Docker
var fontsDir = System.IO.Path.Combine(AppContext.BaseDirectory, "Fonts");
if (System.IO.Directory.Exists(fontsDir))
{
    foreach (var ttf in System.IO.Directory.GetFiles(fontsDir, "*.ttf"))
        QuestPDF.Drawing.FontManager.RegisterFont(System.IO.File.OpenRead(ttf));
}

// Persist Data Protection keys in the database so they survive container restarts
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<AppDbContext>()
    .SetApplicationName("InvoiceMS");

// Trust the reverse proxy headers from Digital Ocean
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                             | ForwardedHeaders.XForwardedProto
                             | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var mvcBuilder = builder.Services.AddControllersWithViews(options =>
{
    // Always parse decimal/float form fields with invariant culture so that
    // values like "148.50" submitted by JavaScript work regardless of the
    // UI language (Arabic ICU locale on Linux uses a different decimal separator).
    options.ModelBinderProviders.Insert(0, new InvoiceMS.Web.Infrastructure.InvariantDateTimeModelBinderProvider());
    options.ModelBinderProviders.Insert(0, new InvoiceMS.Web.Infrastructure.InvariantDecimalModelBinderProvider());
});
if (builder.Environment.IsDevelopment())
{
    mvcBuilder.AddRazorRuntimeCompilation();
}

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "en", "ar" };
    options.SetDefaultCulture("ar")
           .AddSupportedCultures(supportedCultures)
           .AddSupportedUICultures(supportedCultures);
    options.RequestCultureProviders.Insert(0,
        new Microsoft.AspNetCore.Localization.CookieRequestCultureProvider());
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (connectionString.StartsWith("Data Source", StringComparison.OrdinalIgnoreCase))
        options.UseSqlite(connectionString);
    else
        options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0)),
            mySqlOptions => mySqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null));
});

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(30);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath        = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan   = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly  = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHealthChecks();

builder.Services.AddMemoryCache();
builder.Services.AddScoped<ISmsService, JawalyService>();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IEmailOtpService, EmailOtpService>();

builder.Services.AddScoped<IVendorService, VendorService>();
builder.Services.AddScoped<ICarrierService, CarrierService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IMatchingService, MatchingService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IStorageService, StorageService>();
builder.Services.AddSingleton<InvoiceMS.Web.Services.SystemLockService>();
builder.Services.AddScoped<ICashReceiptService, CashReceiptService>();
builder.Services.AddScoped<IVendorPaymentService, VendorPaymentService>();
builder.Services.AddScoped<ICarrierPaymentService, CarrierPaymentService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<ISandInvoiceService, SandInvoiceService>();
builder.Services.AddScoped<IEquipmentCompanyService, EquipmentCompanyService>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddScoped<IEquipmentCardService, EquipmentCardService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IEquipmentCompanyPaymentService, EquipmentCompanyPaymentService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IEmployeeAdvanceService, EmployeeAdvanceService>();
builder.Services.AddScoped<IDailyReportService, DailyReportService>();
builder.Services.AddScoped<IWeeklyReportService, WeeklyReportService>();
builder.Services.AddScoped<IAccountingService, AccountingService>();
builder.Services.AddScoped<IFixedAssetService, FixedAssetService>();
builder.Services.AddScoped<IBankService, BankService>();
builder.Services.AddScoped<ICostCenterService, CostCenterService>();
builder.Services.AddScoped<ISystemSettingsService, SystemSettingsService>();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Security headers
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Frame-Options"]        = "SAMEORIGIN";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"]        = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Permissions-Policy"]     = "geolocation=(), microphone=(), camera=()";
    await next();
});

app.UseStaticFiles();
app.UseRequestLocalization();

// Pin number formatting to en-US (comma thousands separator, dot decimal)
// while keeping the UI language (Arabic/English) from the cookie unchanged.
app.Use(async (ctx, next) =>
{
    var enUs = System.Globalization.CultureInfo.GetCultureInfo("en-US");
    var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.CurrentCulture.Clone();
    culture.NumberFormat = enUs.NumberFormat;
    System.Globalization.CultureInfo.CurrentCulture = culture;
    await next();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<InvoiceMS.Web.Infrastructure.SystemLockMiddleware>();

app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ── Startup: migrate DB and seed admin user ──
// Only attempt to create the Docker data directory in production
if (!app.Environment.IsDevelopment())
{
    var dataPath = "/app/data";
    if (!Directory.Exists(dataPath))
        Directory.CreateDirectory(dataPath);
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (connectionString.StartsWith("Data Source", StringComparison.OrdinalIgnoreCase))
    {
        db.Database.EnsureCreated();
    }
    else
    {
        var retries = 0;
        while (true)
        {
            try { db.Database.Migrate(); break; }
            catch (Exception ex) when (retries < 5)
            {
                retries++;
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                logger.LogWarning(ex, "DB migration failed (attempt {Attempt}/5), retrying in 5 s…", retries);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }

    // Ensure DailyReport user-based columns exist (uses information_schema — works on all MySQL versions)
    if (!connectionString.StartsWith("Data Source", StringComparison.OrdinalIgnoreCase))
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync();

        async Task<bool> ColExists(string col)
        {
            using var c = conn.CreateCommand();
            c.CommandText = "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'DailyReports' AND COLUMN_NAME = @col";
            var p = c.CreateParameter(); p.ParameterName = "@col"; p.Value = col;
            c.Parameters.Add(p);
            return Convert.ToInt64(await c.ExecuteScalarAsync()) > 0;
        }

        async Task Exec(string sql)
        {
            try { using var c = conn.CreateCommand(); c.CommandText = sql; await c.ExecuteNonQueryAsync(); } catch { }
        }

        if (!await ColExists("UserId"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN UserId VARCHAR(450) NOT NULL DEFAULT ''");

        if (!await ColExists("UserDisplayName"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN UserDisplayName VARCHAR(200) NOT NULL DEFAULT ''");

        if (!await ColExists("AdminComment"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN AdminComment VARCHAR(2000) NOT NULL DEFAULT ''");

        if (!await ColExists("AdminCommentedAt"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN AdminCommentedAt DATETIME NULL");

        if (!await ColExists("AttachmentPath"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN AttachmentPath VARCHAR(500) NOT NULL DEFAULT ''");

        if (!await ColExists("AttachmentFileName"))
            await Exec("ALTER TABLE DailyReports ADD COLUMN AttachmentFileName VARCHAR(260) NOT NULL DEFAULT ''");

        // Make EmployeeId nullable so reports can exist without an employee link
        async Task<bool> ColNullable(string col)
        {
            using var c = conn.CreateCommand();
            c.CommandText = "SELECT IS_NULLABLE FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'DailyReports' AND COLUMN_NAME = @col";
            var p = c.CreateParameter(); p.ParameterName = "@col"; p.Value = col;
            c.Parameters.Add(p);
            var result = await c.ExecuteScalarAsync();
            return result?.ToString() == "YES";
        }

        if (!await ColNullable("EmployeeId"))
        {
            await Exec("ALTER TABLE DailyReports DROP FOREIGN KEY FK_DailyReports_Employees_EmployeeId");
            await Exec("ALTER TABLE DailyReports MODIFY COLUMN EmployeeId CHAR(36) NULL");
            await Exec("ALTER TABLE DailyReports ADD CONSTRAINT FK_DailyReports_Employees_EmployeeId FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE SET NULL");
        }
    }

    var userManager  = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager  = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    if (!await roleManager.RoleExistsAsync("SuperAdmin"))
        await roleManager.CreateAsync(new IdentityRole("SuperAdmin"));

    if (!await roleManager.RoleExistsAsync("Admin"))
        await roleManager.CreateAsync(new IdentityRole("Admin"));

    if (!await roleManager.RoleExistsAsync("User"))
        await roleManager.CreateAsync(new IdentityRole("User"));

    // Remove the legacy seed account if it still exists
    var legacySeedUser = await userManager.FindByEmailAsync("admin@invoicems.com");
    if (legacySeedUser != null)
        await userManager.DeleteAsync(legacySeedUser);

    // Only seed a default admin account if no SuperAdmin exists yet.
    // Once a real SuperAdmin is in place, this block is skipped permanently.
    var hasSuperAdmin = (await userManager.GetUsersInRoleAsync("SuperAdmin")).Any();
    if (!hasSuperAdmin)
    {
        var adminEmail    = builder.Configuration["Admin:Email"]    ?? "admin@invoicems.com";
        var adminPassword = builder.Configuration["Admin:Password"] ?? "Admin1234#";
        var adminPhone    = builder.Configuration["Admin:Phone"];

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new IdentityUser
            {
                UserName             = adminEmail,
                Email                = adminEmail,
                EmailConfirmed       = true,
                PhoneNumber          = adminPhone,
                PhoneNumberConfirmed = adminPhone is not null
            };
            await userManager.CreateAsync(adminUser, adminPassword);
        }
        else if (!string.IsNullOrWhiteSpace(adminPhone) && adminUser.PhoneNumber != adminPhone)
        {
            adminUser.PhoneNumber          = adminPhone;
            adminUser.PhoneNumberConfirmed = true;
            await userManager.UpdateAsync(adminUser);
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            await userManager.AddToRoleAsync(adminUser, "Admin");
    }

    // Assign SuperAdmin role and all permissions to the designated user (phone: 0534186864)
    var superAdminPhone = "0534186864";
    var superAdminUser = userManager.Users.FirstOrDefault(u => u.PhoneNumber == superAdminPhone);
    if (superAdminUser != null)
    {
        if (!await userManager.IsInRoleAsync(superAdminUser, "SuperAdmin"))
            await userManager.AddToRoleAsync(superAdminUser, "SuperAdmin");
        if (!await userManager.IsInRoleAsync(superAdminUser, "Admin"))
            await userManager.AddToRoleAsync(superAdminUser, "Admin");

        var existingClaims = await userManager.GetClaimsAsync(superAdminUser);
        var existingPerms  = existingClaims
            .Where(c => c.Type == InvoiceMS.Application.Constants.Permissions.ClaimType)
            .Select(c => c.Value)
            .ToHashSet();
        foreach (var perm in InvoiceMS.Application.Constants.Permissions.All())
        {
            if (!existingPerms.Contains(perm))
                await userManager.AddClaimAsync(superAdminUser,
                    new System.Security.Claims.Claim(
                        InvoiceMS.Application.Constants.Permissions.ClaimType, perm));
        }
    }

    // Ensure agelan27@gmail.com always has DailyReports permissions
    var agelanUser = await userManager.FindByEmailAsync("agelan27@gmail.com");
    if (agelanUser != null)
    {
        var agelanClaims = await userManager.GetClaimsAsync(agelanUser);
        var agelanPerms  = agelanClaims.Where(c => c.Type == InvoiceMS.Application.Constants.Permissions.ClaimType).Select(c => c.Value).ToHashSet();
        var dailyReportPerms = new[]
        {
            InvoiceMS.Application.Constants.Permissions.DailyReports.View,
            InvoiceMS.Application.Constants.Permissions.DailyReports.Add,
            InvoiceMS.Application.Constants.Permissions.DailyReports.Edit,
            InvoiceMS.Application.Constants.Permissions.DailyReports.Delete,
        };
        var missing = dailyReportPerms.Where(p => !agelanPerms.Contains(p)).ToList();
        if (missing.Count > 0)
        {
            foreach (var perm in missing)
                await userManager.AddClaimAsync(agelanUser, new System.Security.Claims.Claim(InvoiceMS.Application.Constants.Permissions.ClaimType, perm));
            await userManager.UpdateSecurityStampAsync(agelanUser);
        }
    }

    // Ensure all Admin (non-SuperAdmin) users have all permission claims assigned.
    // This runs once per admin on first deploy; UpdateSecurityStamp forces a re-login
    // so the new claims are picked up immediately.
    var adminUsers = await userManager.GetUsersInRoleAsync("Admin");
    foreach (var au in adminUsers)
    {
        if (await userManager.IsInRoleAsync(au, "SuperAdmin")) continue;
        var auClaims     = await userManager.GetClaimsAsync(au);
        var auPerms      = auClaims.Where(c => c.Type == InvoiceMS.Application.Constants.Permissions.ClaimType).Select(c => c.Value).ToHashSet();
        var missingPerms = InvoiceMS.Application.Constants.Permissions.All().Where(p => !auPerms.Contains(p)).ToList();
        if (missingPerms.Count > 0)
        {
            foreach (var perm in missingPerms)
                await userManager.AddClaimAsync(au, new System.Security.Claims.Claim(InvoiceMS.Application.Constants.Permissions.ClaimType, perm));
            await userManager.UpdateSecurityStampAsync(au);
        }
    }

    // Ensure every other user has at least the "User" role
    var allUsers = userManager.Users.ToList();
    foreach (var u in allUsers)
    {
        var roles = await userManager.GetRolesAsync(u);
        if (roles.Count == 0)
            await userManager.AddToRoleAsync(u, "User");
    }

    // Bulk-match loading orders against existing vendor invoices
    var vendorNumbers = await db.Invoices
        .Where(i => i.InvoiceType == InvoiceMS.Domain.Enums.InvoiceType.Vendor
                 && !i.IsDeleted
                 && i.InvoiceNumber != null && i.InvoiceNumber != "")
        .Select(i => i.InvoiceNumber.Trim())
        .ToListAsync();

    var numberSet = new HashSet<string>(vendorNumbers, StringComparer.OrdinalIgnoreCase);

    var loadingOrders = await db.LoadingOrders
        .Where(o => o.ReceiptNumber != null && o.ReceiptNumber != "")
        .ToListAsync();

    foreach (var o in loadingOrders)
    {
        var shouldMatch = numberSet.Contains(o.ReceiptNumber.Trim());
        if (shouldMatch && !o.IsMatched)      { o.IsMatched = true;  o.MatchedAt = DateTime.UtcNow; }
        else if (!shouldMatch && o.IsMatched) { o.IsMatched = false; o.MatchedAt = null; }
    }
    await db.SaveChangesAsync();

    var bankService = scope.ServiceProvider.GetRequiredService<IBankService>();
    await bankService.SyncAccountNodesAsync();
}

app.Run();
