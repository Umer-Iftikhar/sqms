using System.ComponentModel.DataAnnotations;

namespace Sqms.Web.ViewModels.Admin;

// Add/Edit department form. Id = 0 means "new"; one view serves both.
public class DepartmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, ErrorMessage = "Name can be at most 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description can be at most 500 characters.")]
    public string? Description { get; set; }

    public bool IsNew => Id == 0;
}

// One row of the Departments table.
public class DepartmentListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int QueryCount { get; set; }
    public int StaffCount { get; set; }

    // Only decides whether the Delete button is enabled; CatalogService checks again.
    public bool CanDelete => QueryCount == 0 && StaffCount == 0;
}
