using InvoiceMS.Web.Services;

namespace InvoiceMS.Web.Infrastructure;

public class SystemLockMiddleware(RequestDelegate next, SystemLockService lockService)
{
    private static readonly string[] _allowed =
        ["/lock", "/account/", "/health", "/css", "/js", "/lib", "/assets", "/favicon", "/uploads"];

    public async Task InvokeAsync(HttpContext context)
    {
        if (lockService.IsLocked)
        {
            var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
            var isAdmin = context.User.Identity?.IsAuthenticated == true
                          && (context.User.IsInRole("Admin") || context.User.IsInRole("SuperAdmin"));

            if (!isAdmin && !_allowed.Any(path.StartsWith))
            {
                context.Response.Redirect("/Lock");
                return;
            }
        }

        await next(context);
    }
}
