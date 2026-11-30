using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Sqms.Core.Common;

namespace Sqms.Api.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    // Builds the CurrentUser every service call needs, from the JWT claims.
    // Same idea as the Web project (which reads the cookie), so QueryService gets
    // the same input from both hosts and enforces the same rules.
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? string.Empty;
        var role = principal.FindFirstValue(SqmsClaimTypes.Role) ?? string.Empty;
        var departmentClaim = principal.FindFirstValue(SqmsClaimTypes.DepartmentId);
        int? departmentId = int.TryParse(departmentClaim, out var id) ? id : null;
        return new CurrentUser(userId, role, departmentId);
    }
}
