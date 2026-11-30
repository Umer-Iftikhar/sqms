namespace Sqms.Core.Models;

public class QueryCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Query> Queries { get; set; } = new List<Query>();
}
