using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Models;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Admin;
using Sqms.Web.ViewModels.Queries;

namespace Sqms.Web.Controllers;

// Admin area: dashboard, users, departments, categories and all queries
// (assign/reassign, close).
// The rules themselves (staff need a department, admin cannot deactivate themselves,
// one role per user) live in AdminService; this controller only maps forms <-> service.
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly AdminService _adminService;
    private readonly CatalogService _catalogService;
    private readonly QueryService _queryService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AdminController(AdminService adminService, CatalogService catalogService,
        QueryService queryService, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _adminService = adminService;
        _catalogService = catalogService;
        _queryService = queryService;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ---------- Dashboard ----------

    // Counts per status and per department. Both are computed in SQL (GROUP BY / COUNT),
    // not by loading every query into memory.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var statusCounts = await _queryService.GetStatusCountsAsync(User.ToCurrentUser());
        var departmentCounts = await _queryService.GetDepartmentCountsAsync();

        var model = new DashboardViewModel
        {
            StatusCounts = statusCounts,
            DepartmentCounts = departmentCounts.Select(d => new DepartmentCountViewModel
            {
                DepartmentId = d.DepartmentId,
                DepartmentName = d.DepartmentName,
                Total = d.Total,
                Open = d.Open
            }).ToList()
        };
        return View(model);
    }

    // ---------- Users: list ----------

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        string myId = User.ToCurrentUser().UserId;
        var users = await _adminService.GetUsersAsync();

        var model = users.Select(u => new UserListItemViewModel
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            RegistrationNo = u.RegistrationNo,
            Role = u.Role,
            DepartmentName = u.DepartmentName,
            IsActive = u.IsActive,
            IsSelf = u.Id == myId
        }).ToList();

        return View(model);
    }

    // ---------- Users: create ----------

    [HttpGet]
    public async Task<IActionResult> CreateUser()
    {
        var model = new UserCreateViewModel();
        await FillDepartmentsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(UserCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillDepartmentsAsync(model);
            return View(model);
        }

        // Identity hashes the password; duplicate email and weak password come back as errors.
        var result = await _adminService.CreateUserAsync(model.FullName, model.Email,
            model.RegistrationNo ?? string.Empty, model.Password, model.Role, model.DepartmentId);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            await FillDepartmentsAsync(model);
            return View(model);
        }

        TempData["Success"] = $"{model.Role} account created for {model.FullName}.";
        return RedirectToAction(nameof(Users));
    }

    // ---------- Users: edit ----------

    [HttpGet]
    public async Task<IActionResult> EditUser(string id)
    {
        var user = await _adminService.GetUserAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var model = new UserEditViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            RegistrationNo = user.RegistrationNo,
            Role = user.Role,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive,
            IsSelf = user.Id == User.ToCurrentUser().UserId
        };
        await FillDepartmentsAsync(model);
        return View(model);
    }

    // The id comes from the URL (/Admin/EditUser/{id}), not from a hidden field.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(string id, UserEditViewModel model)
    {
        string myId = User.ToCurrentUser().UserId;
        model.Id = id;
        model.IsSelf = id == myId;

        if (!ModelState.IsValid)
        {
            await FillDepartmentsAsync(model);
            return View(model);
        }

        // AdminService refuses if the admin tries to deactivate or demote themselves.
        var result = await _adminService.UpdateUserAsync(myId, id, model.FullName, model.Email,
            model.RegistrationNo ?? string.Empty, model.Role, model.DepartmentId, model.IsActive);

        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            await FillDepartmentsAsync(model);
            return View(model);
        }

        // UpdateUserAsync changes the security stamp so the edited user's old cookie
        // stops working. If the admin edited their own account, re-issue their cookie
        // now, otherwise they would be logged out within a minute.
        if (model.IsSelf)
        {
            var me = await _userManager.FindByIdAsync(myId);
            if (me != null)
            {
                await _signInManager.RefreshSignInAsync(me);
            }
        }

        TempData["Success"] = $"{model.FullName} has been updated.";
        return RedirectToAction(nameof(Users));
    }

    // ---------- Users: activate / deactivate ----------

    // POST only (it changes data). Deactivated users cannot log in, and an existing
    // session ends within a minute because AdminService updates the security stamp.
    [HttpPost]
    [ValidateAntiForgeryToken]
    // [BindRequired]: without it a missing or garbage isActive would silently bind as
    // false and DEACTIVATE the user. Now it is a ModelState error -> 400.
    public async Task<IActionResult> SetActive(string id, [BindRequired] bool isActive)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var result = await _adminService.SetActiveAsync(User.ToCurrentUser().UserId, id, isActive);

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
            TempData["Success"] = isActive ? "User activated." : "User deactivated.";
        }
        return RedirectToAction(nameof(Users));
    }

    // ---------- Departments ----------

    [HttpGet]
    public async Task<IActionResult> Departments()
    {
        var departments = await _catalogService.GetDepartmentUsageAsync();
        var model = departments.Select(d => new DepartmentListItemViewModel
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            QueryCount = d.QueryCount,
            StaffCount = d.StaffCount
        }).ToList();
        return View(model);
    }

    [HttpGet]
    public IActionResult CreateDepartment()
    {
        return View("DepartmentForm", new DepartmentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(DepartmentFormViewModel model)
    {
        model.Id = 0;   // always a new department, whatever was posted
        if (!ModelState.IsValid)
        {
            return View("DepartmentForm", model);
        }

        var result = await _catalogService.CreateDepartmentAsync(model.Name, model.Description);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Message!);   // duplicate name
            return View("DepartmentForm", model);
        }

        TempData["Success"] = $"Department \"{model.Name.Trim()}\" created.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpGet]
    public async Task<IActionResult> EditDepartment(int id)
    {
        var department = await _catalogService.GetDepartmentAsync(id);
        if (department == null)
        {
            return NotFound();
        }

        var model = new DepartmentFormViewModel
        {
            Id = department.Id,
            Name = department.Name,
            Description = department.Description
        };
        return View("DepartmentForm", model);
    }

    // The id comes from the URL (/Admin/EditDepartment/3), not from a hidden field.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDepartment(int id, DepartmentFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View("DepartmentForm", model);
        }

        var result = await _catalogService.UpdateDepartmentAsync(id, model.Name, model.Description);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Message!);
            return View("DepartmentForm", model);
        }

        TempData["Success"] = $"Department \"{model.Name.Trim()}\" updated.";
        return RedirectToAction(nameof(Departments));
    }

    // Blocked while the department has queries or staff (CatalogService checks;
    // the Restrict foreign keys in the database would refuse it too).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();   // id in the URL is not a number
        }

        var result = await _catalogService.DeleteDepartmentAsync(id);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Department deleted.";
        }
        else
        {
            TempData["Error"] = result.Message;
        }
        return RedirectToAction(nameof(Departments));
    }

    // ---------- Categories ----------

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _catalogService.GetCategoryUsageAsync();
        var model = categories.Select(c => new CategoryListItemViewModel
        {
            Id = c.Id,
            Name = c.Name,
            QueryCount = c.QueryCount
        }).ToList();
        return View(model);
    }

    [HttpGet]
    public IActionResult CreateCategory()
    {
        return View("CategoryForm", new CategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
    {
        model.Id = 0;
        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        var result = await _catalogService.CreateCategoryAsync(model.Name);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Message!);
            return View("CategoryForm", model);
        }

        TempData["Success"] = $"Category \"{model.Name.Trim()}\" created.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _catalogService.GetCategoryAsync(id);
        if (category == null)
        {
            return NotFound();
        }
        return View("CategoryForm", new CategoryFormViewModel { Id = category.Id, Name = category.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View("CategoryForm", model);
        }

        var result = await _catalogService.UpdateCategoryAsync(id, model.Name);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Message!);
            return View("CategoryForm", model);
        }

        TempData["Success"] = $"Category \"{model.Name.Trim()}\" updated.";
        return RedirectToAction(nameof(Categories));
    }

    // Blocked while any query uses the category.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();   // id in the URL is not a number
        }

        var result = await _catalogService.DeleteCategoryAsync(id);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Category deleted.";
        }
        else
        {
            TempData["Error"] = result.Message;
        }
        return RedirectToAction(nameof(Categories));
    }

    // ---------- All queries ----------

    // Filters come from the query string (GET form), e.g. /Admin/Queries?status=Submitted,
    // so a filtered list can be bookmarked or refreshed. An invalid value is simply ignored.
    [HttpGet]
    public async Task<IActionResult> Queries(QueryStatus? status, QueryPriority? priority, int? departmentId)
    {
        var queries = await _queryService.GetListAsync(User.ToCurrentUser(), status, priority, departmentId);

        var model = new AdminQueryListViewModel
        {
            Status = status,
            Priority = priority,
            DepartmentId = departmentId,
            Departments = await GetDepartmentItemsAsync(),
            Queries = queries.Select(q => new AdminQueryListItemViewModel
            {
                Id = q.Id,
                Title = q.Title,
                StudentName = q.Student.FullName,
                CategoryName = q.Category.Name,
                DepartmentName = q.Department?.Name,
                AssignedStaffName = q.AssignedStaff?.FullName,
                Priority = q.Priority,
                Status = q.Status,
                CreatedOn = q.CreatedOn
            }).ToList()
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> QueryDetails(int id)
    {
        var model = await BuildQueryDetailsModelAsync(id);
        if (model == null)
        {
            return NotFound();
        }
        return View(model);
    }

    // Assign (Submitted -> Assigned) or reassign to another department.
    // QueryService sets the department, clears the staff handler and sets status Assigned.
    // The form fields are named "Assign.DepartmentId", hence Bind(Prefix = "Assign").
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, [Bind(Prefix = "Assign")] AssignViewModel assign)
    {
        if (!ModelState.IsValid)
        {
            var model = await BuildQueryDetailsModelAsync(id);
            if (model == null)
            {
                return NotFound();
            }
            model.Assign = assign;
            return View(nameof(QueryDetails), model);
        }

        var result = await _queryService.AssignAsync(User.ToCurrentUser(), id, assign.DepartmentId!.Value);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Query assigned. Staff of that department can now see it.";
        }
        else
        {
            TempData["Error"] = result.Message;   // e.g. Closed, same department
        }
        return RedirectToAction(nameof(QueryDetails), new { id });
    }

    // Admin may close any open query (SPEC 2).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseQuery(int id)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();   // id in the URL is not a number
        }

        var result = await _queryService.ChangeStatusAsync(User.ToCurrentUser(), id, QueryStatus.Closed);
        if (result.Status == ResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Query closed.";
        }
        else
        {
            TempData["Error"] = result.Message;   // e.g. already Closed
        }
        return RedirectToAction(nameof(QueryDetails), new { id });
    }

    // ---------- Helpers ----------

    // Admin sees every query, including internal notes (QueryService only hides them from students).
    private async Task<AdminQueryDetailsViewModel?> BuildQueryDetailsModelAsync(int id)
    {
        var result = await _queryService.GetDetailsAsync(User.ToCurrentUser(), id);
        if (!result.Succeeded)
        {
            return null;
        }

        var query = result.Data!;
        return new AdminQueryDetailsViewModel
        {
            Id = query.Id,
            Title = query.Title,
            Description = query.Description,
            StudentName = query.Student.FullName,
            StudentEmail = query.Student.Email ?? string.Empty,
            CategoryName = query.Category.Name,
            DepartmentId = query.DepartmentId,
            DepartmentName = query.Department?.Name,
            AssignedStaffName = query.AssignedStaff?.FullName,
            Priority = query.Priority,
            Status = query.Status,
            CreatedOn = query.CreatedOn,
            WasReopened = query.WasReopened,
            Assign = new AssignViewModel { DepartmentId = query.DepartmentId },
            Departments = await GetDepartmentItemsAsync(),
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

    private async Task<IEnumerable<SelectListItem>> GetDepartmentItemsAsync()
    {
        var departments = await _catalogService.GetDepartmentsAsync();
        return departments.Select(d => new SelectListItem(d.Name, d.Id.ToString())).ToList();
    }

    // Department dropdown must be refilled every time the form is shown (not posted back).
    private async Task FillDepartmentsAsync(UserFormViewModel model)
    {
        var departments = await _catalogService.GetDepartmentsAsync();
        model.Departments = departments.Select(d => new SelectListItem(d.Name, d.Id.ToString()));
    }
}
