using Microsoft.AspNetCore.Identity;

using System.ComponentModel.DataAnnotations;

namespace Sqms.Core.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    // Student registration number; empty for staff/admin.
    [MaxLength(30)]
    public string RegistrationNo { get; set; } = string.Empty;

    // Set for Staff; null for Student/Admin.
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Deactivated users are blocked at login (SPEC 3) regardless of role.
    public bool IsActive { get; set; } = true;
}
