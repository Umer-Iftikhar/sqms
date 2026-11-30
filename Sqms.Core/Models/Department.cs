using System.ComponentModel.DataAnnotations;

namespace Sqms.Core.Models;

public class Department
{
    public int Id { get; set; }
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<ApplicationUser> StaffMembers { get; set; } = new List<ApplicationUser>();
    public ICollection<Query> Queries { get; set; } = new List<Query>();
}
