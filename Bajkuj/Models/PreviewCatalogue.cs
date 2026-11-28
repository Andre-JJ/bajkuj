namespace Bajkuj.Models;

public static class PreviewCatalogue
{
    private static readonly TimeZoneInfo RentalTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");

    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, RentalTimeZone).DateTime);

    public static IReadOnlyList<BikeStock> Stock { get; } =
    [
        new(new(101, "Kellys Avenue 30", "Mestský", 8m, 27m, new(2026, 9, 15)), 10, 10, 0),
        new(new(102, "CTM Rambler 2.0", "Horský", 12.50m, 31m, new(2026, 9, 28)), 0, 5, 0),
        new(new(103, "Cube Touring Hybrid ONE", "Elektrobicykel", 22m, 36m, new(2026, 10, 6)), 0, 4, 4),
        new(new(104, "CTM Bora 2.0", "Mestský", 9m, 29m, new(2026, 10, 12)), 7, 7, 0),
        new(new(105, "Giant Escape 3", "Trekingový", 11m, 32m, new(2026, 10, 14)), 12, 12, 0),
        new(new(106, "Merida Big Nine 20", "Horský", 13m, 33m, new(2026, 10, 19)), 6, 6, 0)
    ];

    public static BikeStock? Find(int id) => Stock.FirstOrDefault(stock => stock.Bike.Id == id);

    public static IReadOnlyList<BikeRental> Rentals(DateOnly today)
    {
        var active = Stock[0].Bike;
        var pending = Stock[3].Bike;
        var past = Stock[4].Bike;
        return
        [
            new(1, active.Id, active.Model, today.AddDays(-7), today.AddDays(-7).AddMonths(1),
                active.CenaZaMesiac, RentalTerm.Monthly, IsTestRental: true),
            new(pending.Id, pending.Id, pending.Model, today, today.AddMonths(1),
                pending.CenaZaMesiac, RentalTerm.Monthly, PaymentPending: true),
            new(3, past.Id, past.Model, today.AddMonths(-2), today.AddMonths(-1),
                past.CenaZaMesiac, RentalTerm.Monthly)
        ];
    }
}
