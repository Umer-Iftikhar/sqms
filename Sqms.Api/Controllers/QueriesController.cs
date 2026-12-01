using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Sqms.Api.Dtos.Queries;
using Sqms.Api.Infrastructure;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Services;

namespace Sqms.Api.Controllers;

// /api/queries: the Assignment 4 endpoints (SPEC 4).
// All business rules are in QueryService (the same class the MVC app uses):
//   - visibility: student = own queries, staff = own department, admin = all;
//     a query the caller may not see is reported as NotFound (404), never 403,
//     so ids cannot be probed,
//   - legal status transitions, reopen once, no replies on Closed, internal notes staff-only.
// This controller only checks the ROLE allowed per endpoint ([Authorize(Roles)] -> 403),
// converts DTOs <-> service calls, and turns service results into status codes.
// [ApiController]: invalid request bodies get 400 automatically (ModelState is always checked).
[ApiController]
[Route("api/queries")]
[Authorize]
public class QueriesController : ControllerBase
{
    private readonly QueryService _queryService;

    public QueriesController(QueryService queryService)
    {
        _queryService = queryService;
    }

    // GET /api/queries?status=InProgress&priority=High&departmentId=1
    // Staff, Admin -> 200 | 401 | 403 (student)
    // Staff only ever get their own department's queries, whatever departmentId they pass.
    [HttpGet]
    [Authorize(Roles = Roles.Staff + "," + Roles.Admin)]
    public async Task<ActionResult<List<QueryListItemDto>>> GetList(
        QueryStatus? status, QueryPriority? priority, int? departmentId)
    {
        var queries = await _queryService.GetListAsync(User.ToCurrentUser(), status, priority, departmentId);
        return Ok(queries.Select(q => q.ToListItemDto()).ToList());
    }

    // GET /api/queries/status-counts   (bonus)
    // Any logged-in user -> 200 | 401
    // Counts only the queries the caller can see (same visibility rule as everywhere):
    // a student gets their own, staff their department, admin everything.
    // Every status is listed, with 0 when there are none.
    [HttpGet("status-counts")]
    public async Task<ActionResult<List<StatusCountDto>>> GetStatusCounts()
    {
        var counts = await _queryService.GetStatusCountsAsync(User.ToCurrentUser());
        return Ok(counts.Select(c => new StatusCountDto { Status = c.Key, Count = c.Value }).ToList());
    }

    // GET /api/queries/5
    // Owner student, staff of the department, admin -> 200 | 401 | 404 (missing or not yours)
    // Internal notes are removed by QueryService when the caller is a student.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<QueryDetailsDto>> GetById(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return ErrorResult(result);
        }
        return Ok(result.Data!.ToDetailsDto());
    }

    // POST /api/queries
    // Student -> 201 + Location: /api/queries/{id} | 400 | 401 | 403 (staff/admin)
    // Status (Submitted), owner (the caller) and date are set by the service, never by the client.
    [HttpPost]
    [Authorize(Roles = Roles.Student)]
    public async Task<ActionResult<QueryDetailsDto>> Create(CreateQueryRequest request)
    {
        var user = User.ToCurrentUser();
        var created = await _queryService.CreateAsync(user, request.Title, request.Description,
            request.CategoryId!.Value, request.Priority!.Value);
        if (!created.Succeeded)
        {
            return ErrorResult(created);   // e.g. category does not exist -> 400
        }

        // Read it back through the service so the response has the names (category, student).
        var details = await _queryService.GetDetailsAsync(user, created.Data!.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Data!.Id }, details.Data!.ToDetailsDto());
    }

    // PUT /api/queries/5/status   body: { "status": "InProgress" }
    // Staff of the department, admin -> 204 | 400 (illegal transition) | 401 | 403 (student) | 404
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = Roles.Staff + "," + Roles.Admin)]
    public async Task<IActionResult> UpdateStatus(int id, UpdateStatusRequest request)
    {
        var result = await _queryService.ChangeStatusAsync(User.ToCurrentUser(), id, request.Status!.Value);
        if (!result.Succeeded)
        {
            return ErrorResult(result);
        }
        return NoContent();
    }

    // POST /api/queries/5/responses   body: { "message": "...", "isInternalNote": false }
    // Owner student, staff of the department -> 201 | 400 (Closed, note by student) | 401 | 403 (admin) | 404
    [HttpPost("{id:int}/responses")]
    [Authorize(Roles = Roles.Student + "," + Roles.Staff)]
    public async Task<ActionResult<ResponseDto>> AddResponse(int id, CreateResponseRequest request)
    {
        var user = User.ToCurrentUser();
        var result = await _queryService.AddResponseAsync(user, id, request.Message, request.IsInternalNote);
        if (!result.Succeeded)
        {
            return ErrorResult(result);
        }

        var response = result.Data!;
        var dto = new ResponseDto
        {
            Id = response.Id,
            Message = response.Message,
            IsInternalNote = response.IsInternalNote,
            CreatedOn = response.CreatedOn,
            ResponderId = response.ResponderId,
            ResponderName = User.FindFirst(JwtRegisteredClaimNames.Name)?.Value ?? string.Empty,
            // The service only lets the owner student or staff reply, so a student reply is the owner's.
            IsFromStudent = user.IsStudent
        };
        // Location points at the query, where the new reply is listed.
        return CreatedAtAction(nameof(GetById), new { id }, dto);
    }

    // DELETE /api/queries/5
    // Admin -> 204 | 401 | 403 (student/staff) | 404
    // Replies are deleted with the query (cascade).
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _queryService.DeleteAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return ErrorResult(result);
        }
        return NoContent();
    }

    // One place that turns a failed ServiceResult into the matching helper method:
    // NotFound (404), Forbid (403) or BadRequest (400).
    private ActionResult ErrorResult(ServiceResult result)
    {
        return result.Status switch
        {
            ResultStatus.NotFound => NotFound(Error(StatusCodes.Status404NotFound, "Query not found.")),
            // Forbid() lets the JWT handler answer 403 (its OnForbidden event writes the JSON body,
            // see Program.cs). In practice [Authorize(Roles)] already stops these callers earlier.
            ResultStatus.Forbidden => Forbid(),
            _ => BadRequest(Error(StatusCodes.Status400BadRequest, result.Message)),   // Invalid
        };
    }

    // The error body: a ProblemDetails (status, title, traceId) made by the framework's factory,
    // so every error is JSON the client can read. Passed to NotFound/BadRequest above.
    private ProblemDetails Error(int statusCode, string? title)
    {
        return ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: statusCode, title: title);
    }
}
