namespace GiveAid.Web.ViewModels;

// Builds the city dropdown list. The master list comes from the Cities table
// (managed by admin). Extra values (like a record's current city) are merged in
// so editing an older record never loses its value.
public static class CityOptions
{
    public static List<string> Build(IEnumerable<string?> master, IEnumerable<string?>? extra = null)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cities = new List<string>();

        void Add(string? city)
        {
            var value = city?.Trim();
            if (string.IsNullOrWhiteSpace(value) || !seen.Add(value))
                return;
            cities.Add(value);
        }

        foreach (var city in master)
            Add(city);

        if (extra != null)
        {
            foreach (var city in extra)
                Add(city);
        }

        return cities.OrderBy(c => c, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
