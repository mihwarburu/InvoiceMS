using System.Security.Claims;
using InvoiceMS.Application.Constants;

namespace InvoiceMS.Web.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static bool HasPermission(this ClaimsPrincipal user, string permission)
    {
        if (user.IsInRole("SuperAdmin")) return true;
        if (user.IsInRole("Admin")) return true;
        return user.HasClaim(Permissions.ClaimType, permission);
    }
}
