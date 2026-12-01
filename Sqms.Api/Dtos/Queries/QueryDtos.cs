using System.ComponentModel.DataAnnotations;
using Sqms.Core.Enums;

namespace Sqms.Api.Dtos.Queries;

// Request and response shapes for /api/queries. Controllers never accept or return the
// Core entities: these DTOs decide exactly which fields travel over the wire.
// [ApiController] rejects a request that breaks these annotations with 400 before the
// action runs; QueryService then checks the business rules (category exists, legal transition...).

// ---------- Requests ----------

// POST /api/queries (student)
public class CreateQueryRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, ErrorMessage = "Title can be at most 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, ErrorMessage = "Description can be at most 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    // Nullable so a missing value fails [Required] instead of silently becoming 0.
    [Required(ErrorMessage = "CategoryId is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be a valid category id.")]
    public int? CategoryId { get; set; }

    // Sent as a name ("Low", "Medium", "High") or a number; EnumDataType rejects undefined numbers.
    [Required(ErrorMessage = "Priority is required.")]
    [EnumDataType(typeof(QueryPriority), ErrorMessage = "Priority must be Low, Medium or High.")]
    public QueryPriority? Priority { get; set; }
}

// PUT /api/queries/{id}/status (staff of the department, admin)
public class UpdateStatusRequest
{
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(QueryStatus),
        ErrorMessage = "Status must be Submitted, Assigned, InProgress, Resolved or Closed.")]
    public QueryStatus? Status { get; set; }
}

// POST /api/queries/{id}/responses (owner student, staff of the department)
public class CreateResponseRequest
{
    [Required(ErrorMessage = "Message is required.")]
    [StringLength(4000, ErrorMessage = "Message can be at most 4000 characters.")]
    public string Message { get; set; } = string.Empty;

    // Only staff may set this; QueryService rejects it for students.
    public bool IsInternalNote { get; set; }
}

// ---------- Responses ----------

// One row of GET /api/queries.
public class QueryListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }          // UTC
    public bool WasReopened { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }           // null until the admin assigns it
    public string? DepartmentName { get; set; }
    public string? AssignedStaffName { get; set; }   // null until a staff member starts it
}

// GET /api/queries/{id} and the body of 201 from POST /api/queries.
public class QueryDetailsDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }          // UTC
    public bool WasReopened { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }

    // Oldest first. Internal notes are already removed by QueryService when a student asks.
    public List<ResponseDto> Responses { get; set; } = new();
}

// One reply in the conversation; also the body of 201 from POST .../responses.
public class ResponseDto
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public DateTime CreatedOn { get; set; }          // UTC
    public string ResponderId { get; set; } = string.Empty;
    public string ResponderName { get; set; } = string.Empty;
    public bool IsFromStudent { get; set; }          // written by the query's student
}

// GET /api/queries/status-counts: one row per status (bonus endpoint).
public class StatusCountDto
{
    public QueryStatus Status { get; set; }
    public int Count { get; set; }
}
