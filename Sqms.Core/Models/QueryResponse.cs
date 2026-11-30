using System.ComponentModel.DataAnnotations;

namespace Sqms.Core.Models;

public class QueryResponse
{
    public int Id { get; set; }

    public int QueryId { get; set; }
    public Query Query { get; set; } = null!;

    public string ResponderId { get; set; } = string.Empty;
    public ApplicationUser Responder { get; set; } = null!;

    [MaxLength(4000)]
    public string Message { get; set; } = string.Empty;

    // Internal notes are staff-only and must never be shown to students (SPEC 3).
    public bool IsInternalNote { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
