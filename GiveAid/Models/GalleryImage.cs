using System.ComponentModel.DataAnnotations;

namespace GiveAid.Web.Models;

// A photo from a program, uploaded by the admin
public class GalleryImage
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string ImagePath { get; set; } = string.Empty;

    public DateTime UploadedOn { get; set; } = DateTime.Now;
}