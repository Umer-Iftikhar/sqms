namespace Sqms.Core.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<ApplicationUser> StaffMembers { get; set; } = new List<ApplicationUser>();
    public ICollection<Query> Queries { get; set; } = new List<Query>();
}
