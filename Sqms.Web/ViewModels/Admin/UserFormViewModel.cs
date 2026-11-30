using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sqms.Core.Common;

namespace Sqms.Web.ViewModels.Admin;

// Fields shared by the admin "Add user" and "Edit user" forms.
// IValidatableObject adds the rules that depend on the chosen role, so their
// messages appear next to the right field like any other validation error.
public abstract class UserFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, ErrorMessage = "Full name can be at most 100 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    // Required for students only (checked in Validate below).
    [StringLength(30, ErrorMessage = "Registration number can be at most 30 characters.")]
    [Display(Name = "Registration no.")]
    public string? RegistrationNo { get; set; }

    [Required(ErrorMessage = "Please select a role.")]
    public string Role { get; set; } = Roles.Student;

    // Required for staff only (checked in Validate below; AdminService checks it again).
    // Range only applies when a value is given (null passes), so it stays optional.
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid department.")]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    // Dropdown items. Filled by the controller, not posted back by the form.
    [ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();

    [ValidateNever]
    public IEnumerable<SelectListItem> RoleOptions =>
        Roles.All.Select(r => new SelectListItem(r, r));

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Role == Roles.Student && string.IsNullOrWhiteSpace(RegistrationNo))
        {
            yield return new ValidationResult("Registration number is required for students.",
                new[] { nameof(RegistrationNo) });
        }
        if (Role == Roles.Staff && DepartmentId == null)
        {
            yield return new ValidationResult("Staff members must belong to a department.",
                new[] { nameof(DepartmentId) });
        }
    }
}
