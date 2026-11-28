namespace Bajkuj.Models;

public record Bicykel(int Id, string Model, string Typ, decimal CenaZaMesiac, decimal CenaZaRok, DateTime DatumPridania)
{
    public string? PhotoPath => Id switch
    {
        101 or 104 or 105 or 106 => $"~/prototype/bikes/{Id}.jpg",
        102 or 103 => $"~/prototype/bikes/{Id}.png",
        _ => null
    };
}

public static class BikeUnit
{
    public const string Available = "dostupny";
    public const string Rented = "prenajaty";
    public const string InService = "v_servise";
}

public record BikeStock(Bicykel Bike, int AvailableUnits, int TotalUnits, int ServiceUnits)
{
    public string Status => AvailableUnits > 0 ? BikeUnit.Available
        : ServiceUnits == TotalUnits && TotalUnits > 0 ? BikeUnit.InService : BikeUnit.Rented;
}
