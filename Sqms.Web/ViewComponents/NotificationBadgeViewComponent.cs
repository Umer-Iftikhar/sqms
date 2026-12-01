using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Common;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;

namespace Sqms.Web.ViewComponents;

// The bell link with the unread count in the navbar (bonus).
// A view component is like a small controller for part of a page: _Layout calls it on
// every page load, it counts the student's unread notifications in the database and
// renders Views/Shared/Components/NotificationBadge/Default.cshtml.
// So the badge is always up to date after any click or refresh, without WebSockets.
public class NotificationBadgeViewComponent : ViewComponent
{
    private readonly NotificationService _notificationService;

    public NotificationBadgeViewComponent(NotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        // Only students get notifications; for anyone else render nothing.
        if (!UserClaimsPrincipal.IsInRole(Roles.Student))
        {
            return Content(string.Empty);
        }

        int unread = await _notificationService.GetUnreadCountAsync(UserClaimsPrincipal.ToCurrentUser().UserId);
        return View(unread);
    }
}
