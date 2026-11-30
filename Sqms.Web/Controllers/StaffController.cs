using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Queries;
using Sqms.Web.ViewModels.Staff;

namespace Sqms.Web.Controllers;

// Staff area: queries of the staff member's own department.
// The department check is NOT done here: QueryService only returns queries whose
// DepartmentId matches the staff member's departmentId claim, and returns NotFound
// for any other query (same rule as students: ids cannot be probed).
[Authorize(Roles = Roles.Staff)]
public class StaffController : Controller
{
    private readonly QueryService _queryService;
    private readonly CatalogService _catalogService;

    public StaffController(QueryService queryService, CatalogService catalogService)
    {
        _queryService = queryService;
        _catalogService = catalogService;
    }

    // ---------- Department list ----------

    // Filters come from the query string (GET form), e.g. /Staff?status=2, so a filtered
    // list can be bookmarked or refreshed. Invalid values are ignored by model binding.
    [HttpGet]
    public async Task<IActionResult> Index(QueryStatus? status, QueryPriority? priority)
    {
        var user = User.ToCurrentUser();

        // A staff member without a department sees nothing (QueryService returns an empty list).
        string? departmentName = null;
        if (user.DepartmentId != null)
        {
            var department = await _catalogService.GetDepartmentAsync(user.DepartmentId.Value);
            departmentName = department?.Name;
        }

        var queries = await _queryService.GetListAsync(user, status, priority);

        var model = new StaffQueryListViewModel
        {
            DepartmentName = departmentName,
            Status = status,
            Priority = priority,
            Queries = queries.Select(q => new StaffQueryListItemViewModel
            {
                Id = q.Id,
                Title = q.Title,
                StudentName = q.Student.FullName,
                CategoryName = q.Category.Name,
                AssignedStaffName = q.AssignedStaff?.FullName,
                Priority = q.Priority,
                Status = q.Status,
                CreatedOn = q.CreatedOn
            }).ToList()
        };
        return View(model);
    }

    // ---------- Details (read-only for now; reply/status/notes come in Phase 5 task 2) ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return NotFound();   // other department's query or missing: same answer
        }

        var query = result.Data!;
        var model = new StaffQueryDetailsViewModel
        {
            Id = query.Id,
            Title = query.Title,
            Description = query.Description,
            StudentName = query.Student.FullName,
            CategoryName = query.Category.Name,
            DepartmentName = query.Department?.Name,
            AssignedStaffName = query.AssignedStaff?.FullName,
            Priority = query.Priority,
            Status = query.Status,
            CreatedOn = query.CreatedOn,
            WasReopened = query.WasReopened,
            Responses = query.Responses.Select(r => new ResponseViewModel
            {
                ResponderName = r.Responder.FullName,
                Message = r.Message,
                CreatedOn = r.CreatedOn,
                IsFromStudent = r.ResponderId == query.StudentId,
                IsInternalNote = r.IsInternalNote
            }).ToList()
        };
        return View(model);
    }
}
