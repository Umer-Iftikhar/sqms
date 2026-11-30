using System.ComponentModel.DataAnnotations;

namespace Sqms.Web.ViewModels.Queries;

// Follow-up message a student posts on their own query.
public class ReplyViewModel
{
    [Required(ErrorMessage = "Message is required.")]
    [StringLength(4000, ErrorMessage = "Message can be at most 4000 characters.")]
    [Display(Name = "Your reply")]
    public string Message { get; set; } = string.Empty;
}
