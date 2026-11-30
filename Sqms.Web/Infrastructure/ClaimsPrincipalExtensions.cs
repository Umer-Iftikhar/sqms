using System.Security.Claims;
using Sqms.Core.Common;

namespace Sqms.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    // Builds the CurrentUser that every service call needs, from the login cookie.
    // Each account has exactly one role in SQMS, so the first role claim is enough.
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var role = principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var departmentClaim = principal.FindFirstValue(SqmsClaimTypes.DepartmentId);
        int? departmentId = int.TryParse(departmentClaim, out var id) ? id : null;
        return new CurrentUser(userId, role, departmentId);
    }
}
