using System.Text.RegularExpressions;

namespace GiveAid.Web.Services;

public class ImageUploadService : IImageUploadService
{
    private const long MaxBytes = 2 * 1024 * 1024;   // 2 MB
    private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".webp" };

    private readonly IWebHostEnvironment _env;

    public ImageUploadService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<(string? WebPath, string? Error)> SaveAsync(IFormFile file, string folder)
    {
        if (file == null || file.Length == 0)
            return (null, "Please choose an image file.");
        if (file.Length > MaxBytes)
            return (null, "The image must be 2 MB or smaller.");

        // The folder name comes from our own code, but is checked anyway
        if (!Regex.IsMatch(folder, "^[a-z0-9-]+$"))
            throw new ArgumentException("Invalid folder name", nameof(folder));

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return (null, "Only PNG, JPG, GIF or WEBP images are allowed.");

        // Check the first bytes of the file to confirm it really is that kind of image
        var header = new byte[12];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        }
        Array.Resize(ref header, read);
        if (!HasValidSignature(extension, header))
            return (null, "This file is not a valid image.");

        var directory = Path.Combine(_env.WebRootPath, "images", folder);
        Directory.CreateDirectory(directory);

        // Random file name: the visitor-supplied name is never used
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using (var target = new FileStream(Path.Combine(directory, fileName), FileMode.Create))
        {
            await file.CopyToAsync(target);
        }

        return ($"/images/{folder}/{fileName}", null);
    }

    public void Delete(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/images/"))
            return;

        var imagesRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "images"));
        var fullPath = Path.GetFullPath(Path.Combine(
            _env.WebRootPath, webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

        // Never delete anything outside wwwroot/images
        if (!fullPath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    // Every image format starts with a recognisable byte pattern
    private static bool HasValidSignature(string extension, byte[] h) => extension switch
    {
        ".png" => h.Length >= 4 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
        ".jpg" or ".jpeg" => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        ".gif" => h.Length >= 4 && h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38,
        ".webp" => h.Length >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                                  && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
        _ => false
    };
}