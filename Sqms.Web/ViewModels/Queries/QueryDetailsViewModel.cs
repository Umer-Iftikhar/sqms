using Sqms.Core.Enums;

namespace Sqms.Web.ViewModels.Queries;

// A query with its conversation, as shown to the student who owns it.
public class QueryDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }
    public bool WasReopened { get; set; }

    // Internal notes are already removed by QueryService for students.
    public List<ResponseViewModel> Responses { get; set; } = new();

    // The follow-up form at the bottom of the page.
    public ReplyViewModel Reply { get; set; } = new();

    // These only decide which buttons are SHOWN. QueryService enforces the
    // same rules again on POST, so a hand-crafted request is still rejected.
    public bool CanReply => Status != QueryStatus.Closed;
    public bool CanClose => Status == QueryStatus.Resolved;
    public bool CanReopen => Status == QueryStatus.Resolved && !WasReopened;
    public bool CanEditOrDelete => Status == QueryStatus.Submitted;
}

// One message in the conversation.
public class ResponseViewModel
{
    public string ResponderName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }

    // True when the student wrote it; used to style "me" vs "staff" messages.
    public bool IsFromStudent { get; set; }

    // Staff-only note. Always false on student pages (QueryService filters notes out
    // for students); used on admin/staff pages to label them.
    public bool IsInternalNote { get; set; }
}
