using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Enums;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.Models;
using Sqms.Web.ViewModels;

namespace Sqms.Web.Controllers;

public class HomeController : Controller
{
    private readonly QueryService _queryService;
    private readonly CatalogService _catalogService;

    public HomeController(QueryService queryService, CatalogService catalogService)
    {
        _queryService = queryService;
        _catalogService = catalogService;
    }

    // Public page (no [Authorize]): anonymous users see Login/Register.
    // Staff additionally see how many open queries their department has.
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel();

        var user = User.ToCurrentUser();
        if (user.IsStaff)
        {
            // Both counts are limited to the staff member's department by QueryService
            // (same VisibleTo rule as the lists), and computed in SQL.
            var statusCounts = await _queryService.GetStatusCountsAsync(user);

            string? departmentName = null;
            if (user.DepartmentId != null)
            {
                departmentName = (await _catalogService.GetDepartmentAsync(user.DepartmentId.Value))?.Name;
            }

            model.StaffSummary = new StaffHomeSummary
            {
                DepartmentName = departmentName,
                OpenCount = await _queryService.GetOpenCountAsync(user),
                AssignedCount = statusCounts[QueryStatus.Assigned],
                InProgressCount = statusCounts[QueryStatus.InProgress]
            };
        }

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
