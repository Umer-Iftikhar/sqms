using System.ComponentModel.DataAnnotations;

namespace Sqms.Web.ViewModels.Admin;

// Add/Edit category form. Id = 0 means "new"; one view serves both.
public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, ErrorMessage = "Name can be at most 100 characters.")]
    public string Name { get; set; } = string.Empty;

    public bool IsNew => Id == 0;
}

// One row of the Categories table.
public class CategoryListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QueryCount { get; set; }

    // Only decides whether the Delete button is enabled; CatalogService checks again.
    public bool CanDelete => QueryCount == 0;
}
