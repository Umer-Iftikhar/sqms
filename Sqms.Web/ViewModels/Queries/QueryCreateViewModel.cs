using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Sqms.Core.Enums;

namespace Sqms.Web.ViewModels.Queries;

// Form a student fills in to submit a new query.
public class QueryCreateViewModel
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, ErrorMessage = "Title can be at most 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int? CategoryId { get; set; }   // nullable so "-- select --" fails [Required]

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, ErrorMessage = "Description can be at most 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a priority.")]
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;

    // Dropdown items. Filled by the controller, not posted back by the form.
    [ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
}
