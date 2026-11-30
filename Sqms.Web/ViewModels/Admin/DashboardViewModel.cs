using Sqms.Core.Enums;

namespace Sqms.Web.ViewModels.Admin;

// Admin dashboard: how many queries are in each status and in each department.
public class DashboardViewModel
{
    // Every status is present (0 if none), in lifecycle order.
    public Dictionary<QueryStatus, int> StatusCounts { get; set; } = new();
    public List<DepartmentCountViewModel> DepartmentCounts { get; set; } = new();

    public int Total => StatusCounts.Values.Sum();
    public int AwaitingAssignment => StatusCounts.GetValueOrDefault(QueryStatus.Submitted);
}

// One row of the per-department table.
public class DepartmentCountViewModel
{
    public int? DepartmentId { get; set; }   // null = "Unassigned" row
    public string DepartmentName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Open { get; set; }            // Assigned + InProgress
}
