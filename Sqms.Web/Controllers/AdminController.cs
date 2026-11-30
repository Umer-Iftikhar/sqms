using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sqms.Core.Common;
using Sqms.Core.Models;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Admin;

namespace Sqms.Web.Controllers;

// Admin area: users (this file, Phase 4 task 1); departments/categories, all queries
// and the dashboard are added in the next Phase 4 tasks.
// The rules themselves (staff need a department, admin cannot deactivate themselves,
// one role per user) live in AdminService; this controller only maps forms <-> service.
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly AdminService _adminService;
    private readonly CatalogService _catalogService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AdminController(AdminService adminService, CatalogService catalogService,
        UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _adminService = adminService;
        _catalogService = catalogService;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // Dashboard comes in Phase 4 task 4; until then the menu's "Dashboard" opens Users.
    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Users));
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
    public async Task<IActionResult> SetActive(string id, bool isActive)
    {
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

    // ---------- Helpers ----------

    // Department dropdown must be refilled every time the form is shown (not posted back).
    private async Task FillDepartmentsAsync(UserFormViewModel model)
    {
        var departments = await _catalogService.GetDepartmentsAsync();
        model.Departments = departments.Select(d => new SelectListItem(d.Name, d.Id.ToString()));
    }
}
