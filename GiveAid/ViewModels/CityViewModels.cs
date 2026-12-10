namespace GiveAid.Web.ViewModels;

public class CityRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CityListViewModel
{
    public List<CityRowViewModel> Cities { get; set; } = new();
    public string NewCityName { get; set; } = string.Empty;
}
