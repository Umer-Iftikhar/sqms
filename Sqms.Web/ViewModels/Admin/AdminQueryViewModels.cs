using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sqms.Core.Enums;
using Sqms.Web.ViewModels.Queries;

namespace Sqms.Web.ViewModels.Admin;

// "All Queries" page: the filter values (from the query string) plus the rows.
public class AdminQueryListViewModel
{
    public QueryStatus? Status { get; set; }
    public QueryPriority? Priority { get; set; }
    public int? DepartmentId { get; set; }

    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
    public List<AdminQueryListItemViewModel> Queries { get; set; } = new();
}

// One row of the admin's query table.
public class AdminQueryListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }      // null = not assigned yet
    public string? AssignedStaffName { get; set; }   // null = no staff has started it
    public QueryPriority Priority { get; set; }
    public QueryStatus Status { get; set; }
    public DateTime CreatedOn { get; set; }
}

// Admin view of one query: everything, including internal notes.
public class AdminQueryDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? AssignedStaffName { get; set; }
    public QueryPriority Priority { get; set; }
    public QueryStatus Status { get; set; }
    public DateTime CreatedOn { get; set; }
    public bool WasReopened { get; set; }

    // Admin sees internal notes (they are only hidden from students).
    public List<ResponseViewModel> Responses { get; set; } = new();

    // The assign/reassign form.
    public AssignViewModel Assign { get; set; } = new();

    [ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();

    // Only decide which controls are SHOWN; QueryService enforces the same rules on POST.
    public bool CanAssign => Status != QueryStatus.Closed;
    public bool CanClose => Status != QueryStatus.Closed;
    public bool IsReassign => DepartmentId != null;
}

// Department chosen in the assign/reassign form.
public class AssignViewModel
{
    // Range: ids start at 1; a forged 0 or negative value is rejected before any lookup.
    [Required(ErrorMessage = "Please select a department.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid department.")]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }
}
