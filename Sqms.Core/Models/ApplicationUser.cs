using Microsoft.AspNetCore.Identity;

namespace Sqms.Core.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string RegistrationNo { get; set; } = string.Empty;

    // Set for Staff; null for Student/Admin.
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Deactivated users are blocked at login (SPEC 3) regardless of role.
    public bool IsActive { get; set; } = true;
}
