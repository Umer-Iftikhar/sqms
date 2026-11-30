using Sqms.Core.Enums;

namespace Sqms.Web.ViewModels.Queries;

// One row of the student's "My Queries" table.
public class QueryListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }   // null until the admin assigns it
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }        // stored in UTC
}
