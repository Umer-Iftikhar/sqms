namespace Sqms.Web.ViewModels.Admin;

// One row of the admin Users table. No password data: AdminService never returns it.
public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RegistrationNo { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public bool IsActive { get; set; }

    // The admin's own row: no Deactivate button (AdminService blocks it anyway).
    public bool IsSelf { get; set; }
}
