using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Queries;

namespace Sqms.Web.Controllers;

// Student area: submit queries, list own queries, read the conversation,
// post follow-ups, close or reopen (once) a Resolved query, edit/delete while Submitted.
// Ownership is NOT checked here: QueryService only returns the caller's own
// queries, and returns NotFound for anyone else's (so ids cannot be probed).
[Authorize(Roles = Roles.Student)]
public class QueriesController : Controller
{
    private readonly QueryService _queryService;
    private readonly CatalogService _catalogService;

    public QueriesController(QueryService queryService, CatalogService catalogService)
    {
        _queryService = queryService;
        _catalogService = catalogService;
    }

    // ---------- My queries ----------

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var queries = await _queryService.GetListAsync(User.ToCurrentUser());

        var model = queries.Select(q => new QueryListItemViewModel
        {
            Id = q.Id,
            Title = q.Title,
            CategoryName = q.Category.Name,
            DepartmentName = q.Department?.Name,
            Status = q.Status,
            Priority = q.Priority,
            CreatedOn = q.CreatedOn
        }).ToList();

        return View(model);
    }

    // ---------- Create ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new QueryCreateViewModel();
        await FillCategoriesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QueryCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync(model);
            return View(model);
        }

        // Status, owner and date are set by the service, never taken from the form.
        var result = await _queryService.CreateAsync(User.ToCurrentUser(), model.Title,
            model.Description, model.CategoryId!.Value, model.Priority);

        if (!result.Succeeded)
        {
            // e.g. category deleted meanwhile, or a forged priority value.
            ModelState.AddModelError(string.Empty, result.Message!);
            await FillCategoriesAsync(model);
            return View(model);
        }

        TempData["Success"] = "Your query has been submitted.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    // ---------- Edit (only while Submitted) ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return NotFound();
        }

        var query = result.Data!;
        // Once the admin has assigned it, the query is "in the system" and frozen.
        if (query.Status != QueryStatus.Submitted)
        {
            TempData["Error"] = "A query can only be edited while it is Submitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new QueryEditViewModel
        {
            Id = query.Id,
            Title = query.Title,
            Description = query.Description,
            CategoryId = query.CategoryId,
            Priority = query.Priority
        };
        await FillCategoriesAsync(model);
        return View(model);
    }

    // The id comes from the URL (/Queries/Edit/5); the service re-checks that the
    // query is the student's own and still Submitted before saving.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QueryEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync(model);
            return View(model);
        }

        var result = await _queryService.UpdateAsync(User.ToCurrentUser(), id, model.Title,
            model.Description, model.CategoryId!.Value, model.Priority);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            // e.g. admin assigned it while the student had the form open.
            ModelState.AddModelError(string.Empty, result.Message!);
            await FillCategoriesAsync(model);
            return View(model);
        }

        TempData["Success"] = "Your query has been updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Delete (only while Submitted) ----------

    // POST only: a GET link must never delete data. The browser confirm() on the
    // Details page is just for the user; the real checks are in QueryService.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();   // id in the URL is not a number
        }

        var result = await _queryService.DeleteAsync(User.ToCurrentUser(), id);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Your query has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Details + conversation ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await BuildDetailsModelAsync(id);
        if (model == null)
        {
            return NotFound();   // missing or someone else's query: same answer
        }
        return View(model);
    }

    // ---------- Follow-up reply ----------

    // The form fields are named "Reply.Message" (they belong to QueryDetailsViewModel.Reply),
    // so Bind(Prefix = "Reply") tells model binding where to find them.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, [Bind(Prefix = "Reply")] ReplyViewModel reply)
    {
        if (!ModelState.IsValid)
        {
            // Show the details page again; the validation message appears under the textbox.
            var model = await BuildDetailsModelAsync(id);
            if (model == null)
            {
                return NotFound();
            }
            model.Reply = reply;
            return View(nameof(Details), model);
        }

        // Students can never post internal notes, so isInternalNote is always false here.
        var result = await _queryService.AddResponseAsync(User.ToCurrentUser(), id, reply.Message,
            isInternalNote: false);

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
            TempData["Success"] = "Your reply has been posted.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Close / reopen ----------

    // Resolved -> Closed: the student accepts the answer.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        return await ChangeStatusAsync(id, QueryStatus.Closed, "Query closed. Thank you!");
    }

    // Resolved -> InProgress: the student is not satisfied. Allowed once only;
    // QueryService checks and sets WasReopened.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reopen(int id)
    {
        return await ChangeStatusAsync(id, QueryStatus.InProgress, "Query reopened. Staff will look at it again.");
    }

    // ---------- Helpers ----------

    // Shared by Close and Reopen: call the service and turn its result into a redirect + message.
    private async Task<IActionResult> ChangeStatusAsync(int id, QueryStatus newStatus, string successMessage)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();   // id in the URL is not a number
        }

        var result = await _queryService.ChangeStatusAsync(User.ToCurrentUser(), id, newStatus);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;   // e.g. "already been reopened once"
        }
        else
        {
            TempData["Success"] = successMessage;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // Loads the query through QueryService (so ownership + internal-note rules apply)
    // and maps it to the view model. Returns null if the student may not see it.
    private async Task<QueryDetailsViewModel?> BuildDetailsModelAsync(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return null;
        }

        var query = result.Data!;
        return new QueryDetailsViewModel
        {
            Id = query.Id,
            Title = query.Title,
            Description = query.Description,
            CategoryName = query.Category.Name,
            DepartmentName = query.Department?.Name,
            Status = query.Status,
            Priority = query.Priority,
            CreatedOn = query.CreatedOn,
            WasReopened = query.WasReopened,
            Responses = query.Responses.Select(r => new ResponseViewModel
            {
                ResponderName = r.Responder.FullName,
                Message = r.Message,
                CreatedOn = r.CreatedOn,
                IsFromStudent = r.ResponderId == query.StudentId
            }).ToList()
        };
    }

    // The category dropdown must be refilled every time the form is shown,
    // including after a failed POST (select lists are not posted back).
    private async Task FillCategoriesAsync(QueryCreateViewModel model)
    {
        var categories = await _catalogService.GetCategoriesAsync();
        model.Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString()));
    }
}
