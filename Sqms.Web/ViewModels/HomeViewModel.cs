namespace Sqms.Web.ViewModels;

// Home page after login. Only staff get the open-query counts (SPEC 3: "open-query
// count on home"); for students and admins StaffSummary stays null.
public class HomeViewModel
{
    public StaffHomeSummary? StaffSummary { get; set; }
}

// Work waiting in the staff member's own department.
public class StaffHomeSummary
{
    public string? DepartmentName { get; set; }   // null = staff member has no department

    // "Open" = still needs staff work: Assigned + InProgress.
    public int OpenCount { get; set; }
    public int AssignedCount { get; set; }    // new, nobody has started yet
    public int InProgressCount { get; set; }
}
