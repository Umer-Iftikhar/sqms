namespace Sqms.Web.ViewModels.Queries;

// Same fields and validation as the create form, plus the id of the query being edited.
// Inheriting avoids copying the data annotations (one place to change a rule).
public class QueryEditViewModel : QueryCreateViewModel
{
    public int Id { get; set; }
}
