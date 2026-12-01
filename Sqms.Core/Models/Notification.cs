using System.ComponentModel.DataAnnotations;

namespace Sqms.Core.Models;

// In-app notification (bonus): a message stored in the database for one user,
// e.g. "Your query 'Fee refund' is now In Progress." It is shown as a badge in the
// navbar on the next page load, so no WebSockets/SignalR are needed.
public class Notification
{
    public int Id { get; set; }

    // Who the notification is for (the student who owns the query).
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    // The query it is about, so the notification can link to it.
    public int QueryId { get; set; }
    public Query Query { get; set; } = null!;

    [MaxLength(300)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
