namespace Sqms.Core.Common;

// Who is calling a service. Web builds it from cookie claims, Api from JWT claims,
// so the services never depend on HttpContext and both hosts share the same rules.
public record CurrentUser(string UserId, string Role, int? DepartmentId)
{
    public bool IsAdmin => Role == Roles.Admin;
    public bool IsStaff => Role == Roles.Staff;
    public bool IsStudent => Role == Roles.Student;
}
