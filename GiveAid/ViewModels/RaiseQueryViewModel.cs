using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GiveAid.Web.ViewModels;

// Help Centre: the form for a new query plus the member's earlier queries
public class RaiseQueryViewModel
{
    [Required(ErrorMessage = "Subject is required"), StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please describe your question"), StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    // Shown below the form, not posted back
    [ValidateNever]
    public List<UserQuery> MyQueries { get; set; } = new();
}