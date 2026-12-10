using System.ComponentModel.DataAnnotations;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GiveAid.Web.ViewModels;

// "I want to take part" form for an upcoming program
public class ProgramInterestViewModel
{
    public int ProgramId { get; set; }

    [StringLength(500)]
    [Display(Name = "Message (optional)")]
    public string? Message { get; set; }

    // Shown on the page, not posted back
    [ValidateNever]
    public WelfareProgram? Program { get; set; }
}