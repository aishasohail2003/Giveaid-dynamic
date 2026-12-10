namespace GiveAid.Web.Services;

public interface IImageUploadService
{
    // Saves an uploaded image under wwwroot/images/<folder>.
    // Returns the web path (for example /images/partners/abc.png) or an error message.
    Task<(string? WebPath, string? Error)> SaveAsync(IFormFile file, string folder);

    // Deletes a previously saved image. Paths outside wwwroot/images are ignored.
    void Delete(string? webPath);
}