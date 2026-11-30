using System.ComponentModel.DataAnnotations;

namespace Sqms.Web.ViewModels.Admin;

// Admin "Edit user": the shared fields plus the active flag.
// The password is not edited here (Identity keeps it hashed; there is no reset in the spec).
public class UserEditViewModel : UserFormViewModel
{
    public string Id { get; set; } = string.Empty;

    [Display(Name = "Active (can log in)")]
    public bool IsActive { get; set; }

    // True when the admin is editing their own account: role and active are then locked.
    public bool IsSelf { get; set; }
}
