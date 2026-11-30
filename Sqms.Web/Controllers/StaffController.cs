using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Queries;
using Sqms.Web.ViewModels.Staff;

namespace Sqms.Web.Controllers;

// Staff area: queries of the staff member's own department; reply, add internal
// notes, move Assigned -> InProgress -> Resolved.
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

    // ---------- Details ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await BuildDetailsModelAsync(id);
        if (model == null)
        {
            return NotFound();   // other department's query or missing: same answer
        }
        return View(model);
    }

    // ---------- Reply / internal note ----------

    // The form fields are named "Reply.Message" / "Reply.IsInternalNote" (they belong to
    // StaffQueryDetailsViewModel.Reply), so Bind(Prefix = "Reply") tells model binding where to look.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, [Bind(Prefix = "Reply")] StaffReplyViewModel reply)
    {
        if (!ModelState.IsValid)
        {
            // Show the details page again; the message appears under the textbox.
            var model = await BuildDetailsModelAsync(id);
            if (model == null)
            {
                return NotFound();
            }
            model.Reply = reply;
            return View(nameof(Details), model);
        }

        // QueryService re-checks: own department, query not Closed, only staff may add notes.
        var result = await _queryService.AddResponseAsync(User.ToCurrentUser(), id, reply.Message,
            reply.IsInternalNote);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;   // e.g. query is Closed
        }
        else
        {
            TempData["Success"] = reply.IsInternalNote
                ? "Internal note added (not visible to the student)."
                : "Reply sent to the student.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Status change ----------

    // One action for both staff transitions; the button posts the target status.
    // QueryService decides whether the move is legal:
    //   Assigned -> InProgress (this staff member becomes the handler)
    //   InProgress -> Resolved
    // Anything else (e.g. a forged "Closed") is rejected with a message.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, QueryStatus newStatus)
    {
        // A value that is not a QueryStatus (e.g. "99") fails model binding; without this
        // check newStatus would silently be the default (Submitted).
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Status must be Submitted, Assigned, InProgress, Resolved or Closed.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _queryService.ChangeStatusAsync(User.ToCurrentUser(), id, newStatus);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;
        }
        else
        {
            TempData["Success"] = newStatus == QueryStatus.InProgress
                ? "You are now handling this query (In progress)."
                : "Query marked as Resolved. The student can now close or reopen it.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Helpers ----------

    // Loads the query through QueryService (so the department rule applies) and maps it.
    // Returns null if this staff member may not see it.
    private async Task<StaffQueryDetailsViewModel?> BuildDetailsModelAsync(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return null;
        }

        var query = result.Data!;
        return new StaffQueryDetailsViewModel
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
    }
}
