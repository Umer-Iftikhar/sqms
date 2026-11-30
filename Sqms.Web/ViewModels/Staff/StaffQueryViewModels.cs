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

// Staff view of one query in their department, including internal notes.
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
}
