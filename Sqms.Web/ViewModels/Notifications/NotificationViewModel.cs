namespace Sqms.Web.ViewModels.Notifications;

// One row on the Notifications page.
public class NotificationViewModel
{
    public int QueryId { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedOn { get; set; }
}
