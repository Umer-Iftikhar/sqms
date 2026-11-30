using Sqms.Core.Models;

namespace Sqms.Api.Dtos.Queries;

// Entity -> DTO copying in one place, written out field by field so it is easy to see
// exactly what leaves the API (no PasswordHash, no full user objects).
// The entities come from QueryService with their navigation properties already loaded.
public static class QueryMappings
{
    public static QueryListItemDto ToListItemDto(this Query q)
    {
        return new QueryListItemDto
        {
            Id = q.Id,
            Title = q.Title,
            Status = q.Status,
            Priority = q.Priority,
            CreatedOn = q.CreatedOn,
            WasReopened = q.WasReopened,
            StudentName = q.Student.FullName,
            CategoryName = q.Category.Name,
            DepartmentId = q.DepartmentId,
            DepartmentName = q.Department?.Name,
            AssignedStaffName = q.AssignedStaff?.FullName
        };
    }

    public static QueryDetailsDto ToDetailsDto(this Query q)
    {
        return new QueryDetailsDto
        {
            Id = q.Id,
            Title = q.Title,
            Description = q.Description,
            Status = q.Status,
            Priority = q.Priority,
            CreatedOn = q.CreatedOn,
            WasReopened = q.WasReopened,
            StudentId = q.StudentId,
            StudentName = q.Student.FullName,
            CategoryId = q.CategoryId,
            CategoryName = q.Category.Name,
            DepartmentId = q.DepartmentId,
            DepartmentName = q.Department?.Name,
            AssignedStaffId = q.AssignedStaffId,
            AssignedStaffName = q.AssignedStaff?.FullName,
            Responses = q.Responses.Select(r => r.ToDto(q.StudentId)).ToList()
        };
    }

    // studentId: the query's student, to mark which replies the student wrote.
    // The Responder navigation must be loaded.
    public static ResponseDto ToDto(this QueryResponse r, string studentId)
    {
        return new ResponseDto
        {
            Id = r.Id,
            Message = r.Message,
            IsInternalNote = r.IsInternalNote,
            CreatedOn = r.CreatedOn,
            ResponderId = r.ResponderId,
            ResponderName = r.Responder.FullName,
            IsFromStudent = r.ResponderId == studentId
        };
    }
}
