using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A user's interest in taking part in an upcoming program
public class ProgramInterest
{
    public int Id { get; set; }

    public int MemberId { get; set; }
    public Member? Member { get; set; }

    public int ProgramId { get; set; }
    public WelfareProgram? Program { get; set; }

    [StringLength(500)]
    public string? Message { get; set; }

    public DateTime SubmittedOn { get; set; } = DateTime.Now;
}