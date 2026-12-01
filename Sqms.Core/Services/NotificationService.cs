using Microsoft.EntityFrameworkCore;
using Sqms.Core.Data;
using Sqms.Core.Models;

namespace Sqms.Core.Services;

// Reads and updates a user's own notifications (bonus).
// Notifications are CREATED by QueryService when a query's status changes.
// Every method takes the logged-in user's id, so a user only ever sees their own.
public class NotificationService
{
    private readonly ApplicationDbContext _db;

    public NotificationService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Navbar badge. Runs on every page load, so it is a single COUNT in SQL.
    public async Task<int> GetUnreadCountAsync(string userId)
    {
        return await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    // Newest first, limited so the page stays short.
    public async Task<List<Notification>> GetLatestAsync(string userId, int count = 30)
    {
        return await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedOn)
            .Take(count)
            .ToListAsync();
    }

    // Marks all of the user's unread notifications as read in one UPDATE statement.
    public async Task MarkAllReadAsync(string userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }
}
