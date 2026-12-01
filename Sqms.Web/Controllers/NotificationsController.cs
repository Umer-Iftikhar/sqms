using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Common;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;
using Sqms.Web.ViewModels.Notifications;

namespace Sqms.Web.Controllers;

// In-app notifications (bonus). Only students receive them (when staff or the admin
// change the status of their query), so only students can open this page.
// The user id always comes from the login cookie, never from the URL, so a student
// can only see and mark their own notifications.
[Authorize(Roles = Roles.Student)]
public class NotificationsController : Controller
{
    private readonly NotificationService _notificationService;

    public NotificationsController(NotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    // GET /Notifications: newest first; unread ones are highlighted.
    // Viewing the page does NOT mark them as read (a GET request must not change data).
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var notifications = await _notificationService.GetLatestAsync(User.ToCurrentUser().UserId);
        var model = notifications.Select(n => new NotificationViewModel
        {
            QueryId = n.QueryId,
            Message = n.Message,
            IsRead = n.IsRead,
            CreatedOn = n.CreatedOn
        }).ToList();
        return View(model);
    }

    // POST /Notifications/MarkAllRead: clears the navbar badge.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notificationService.MarkAllReadAsync(User.ToCurrentUser().UserId);
        TempData["Success"] = "All notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }
}
