namespace GiveAid.Web.Services;

// Default cover photos for the causes, used when an admin has not uploaded one.
// The files live in wwwroot/images and are named after the cause they represent.
public static class CauseImageLookup
{
    private static readonly (string[] Keywords, string Path)[] Defaults =
    {
        (new[] { "disabled", "disabilit", "special", "handicap" }, "/images/disabled.jpg"),
        (new[] { "educat", "school", "literacy" }, "/images/education.jpg"),
        (new[] { "elderly", "senior", "old age" }, "/images/elderly.jpg"),
        (new[] { "employ", "job", "skill", "training" }, "/images/employment.jpg"),
        (new[] { "environment", "climate", "green" }, "/images/environment.webp"),
        (new[] { "children", "child", "youth" }, "/images/children.jpg")
    };

    // Returns the matching image path, or null when no image fits the cause.
    public static string? For(string? causeName)
    {
        if (string.IsNullOrWhiteSpace(causeName))
            return null;

        var name = causeName.Trim();

        foreach (var (keywords, path) in Defaults)
        {
            if (keywords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                return path;
        }

        return null;
    }
}
