using System.ComponentModel.DataAnnotations;
using Sqms.Core.Enums;

namespace Sqms.Core.Models;

public class Query
{
    public int Id { get; set; }
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;
    public QueryStatus Status { get; set; } = QueryStatus.Submitted;
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    // Student is allowed to reopen a Resolved query exactly once (SPEC 2).
    public bool WasReopened { get; set; }

    public string StudentId { get; set; } = string.Empty;
    public ApplicationUser Student { get; set; } = null!;

    public int CategoryId { get; set; }
    public QueryCategory Category { get; set; } = null!;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public string? AssignedStaffId { get; set; }
    public ApplicationUser? AssignedStaff { get; set; }

    public ICollection<QueryResponse> Responses { get; set; } = new List<QueryResponse>();
}
