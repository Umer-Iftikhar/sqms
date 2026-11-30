namespace Sqms.Core.Common;

// Custom claim names shared by the cookie (Web) and the JWT (Api).
public static class SqmsClaimTypes
{
    public const string DepartmentId = "departmentId";

    // Role claim name inside the JWT (the cookie uses Identity's own ClaimTypes.Role).
    public const string Role = "role";
}
