using System.ComponentModel.DataAnnotations;
using Sqms.Core.Enums;
using Sqms.Web.ViewModels.Queries;

namespace Sqms.Web.ViewModels.Staff;

// Staff "Department Queries" page: filter values (from the query string) plus the rows.
public class StaffQueryListViewModel
{
    public string? DepartmentName { get; set; }   // null = staff member has no department

    public QueryStatus? Status { get; set; }
    public QueryPriority? Priority { get; set; }

    public List<StaffQueryListItemViewModel> Queries { get; set; } = new();
}

// One row of the staff query table.
public class StaffQueryListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? AssignedStaffName { get; set; }   // who started working on it
    public QueryPriority Priority { get; set; }
    public QueryStatus Status { get; set; }
    public DateTime CreatedOn { get; set; }
}

// Staff view of one query in their department, including internal notes,
// with the reply form and the status buttons.
public class StaffQueryDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? AssignedStaffName { get; set; }
    public QueryPriority Priority { get; set; }
    public QueryStatus Status { get; set; }
    public DateTime CreatedOn { get; set; }
    public bool WasReopened { get; set; }

    // Staff see internal notes (QueryService only hides them from students).
    public List<ResponseViewModel> Responses { get; set; } = new();

    // The reply / internal note form at the bottom of the page.
    public StaffReplyViewModel Reply { get; set; } = new();

    // These only decide which controls are SHOWN. QueryService enforces the same
    // rules again on POST, so a hand-crafted request is still rejected.
    public bool CanReply => Status != QueryStatus.Closed;
    public bool CanStart => Status == QueryStatus.Assigned;      // Assigned -> InProgress
    public bool CanResolve => Status == QueryStatus.InProgress;  // InProgress -> Resolved
}

// Reply (visible to the student) or internal note (staff/admin only).
public class StaffReplyViewModel
{
    [Required(ErrorMessage = "Message is required.")]
    [StringLength(4000, ErrorMessage = "Message can be at most 4000 characters.")]
    [Display(Name = "Message")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Internal note (hidden from the student)")]
    public bool IsInternalNote { get; set; }
}
