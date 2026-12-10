using Bajkuj.Data;
using Bajkuj.Models;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Services;

public static class RentalAvailabilityRules
{
    public const string PendingStatus = "CAKA";
    public const string ApprovedStatus = "PRENAJATY";
    public const string RejectedStatus = "ZAMIETNUTY";

    public static bool IsEligible(Bicykel bicycle) => Bicykel.IsAvailable(bicycle);

    public static IQueryable<Prenajom> BlockingRentals(ApplicationDbContext db,
        DateTime requestedStart, DateTime requestedEndInclusive, DateTime utcNow)
    {
        var start = requestedStart.Date;
        var endExclusive = requestedEndInclusive.Date.AddDays(1);
        var holdExpiryCutoff = utcNow.AddMinutes(-30);

        return db.Prenajmy.AsNoTracking().Where(rental =>
            rental.DatumOd < endExclusive &&
            (!rental.DatumDo.HasValue || rental.DatumDo.Value >= start) &&
            (rental.Stav == ApprovedStatus ||
             rental.Stav == PendingStatus &&
             (rental.Zmluva == null ||
              rental.Zmluva.Stav != "Zamietnutá" && rental.Zmluva.Stav != "Zamietnuté") &&
             (rental.Zmluva == null || !rental.Zmluva.DatumVytvorenia.HasValue ||
              rental.Zmluva.DatumVytvorenia.Value > holdExpiryCutoff)));
    }

    public static async Task<Dictionary<int, string>> GetCatalogAvailabilityAsync(ApplicationDbContext db,
        IReadOnlyCollection<Bicykel> bicycles, DateTime rentalStart, DateTime rentalEndInclusive,
        DateTime utcNow, CancellationToken cancellationToken)
    {
        if (bicycles.Count == 0)
            return [];

        var bicycleIds = bicycles.Select(bicycle => bicycle.Id).ToArray();
        var blockingRentals = await BlockingRentals(db, rentalStart, rentalEndInclusive, utcNow)
            .Where(rental => bicycleIds.Contains(rental.BicykelId))
            .Select(rental => new
            {
                rental.BicykelId,
                rental.Stav,
                rental.DatumOd,
                rental.DatumDo
            })
            .ToListAsync(cancellationToken);

        var start = rentalStart.Date;
        var blockingByBicycle = blockingRentals.GroupBy(rental => rental.BicykelId)
            .ToDictionary(group => group.Key, group => group.ToList());
        var statuses = new Dictionary<int, string>(bicycles.Count);
        foreach (var bicycle in bicycles)
        {
            if (!IsEligible(bicycle))
            {
                statuses[bicycle.Id] = bicycle.Stav.ToLowerInvariant();
                continue;
            }

            if (!blockingByBicycle.TryGetValue(bicycle.Id, out var rentals))
            {
                statuses[bicycle.Id] = "dostupny";
                continue;
            }

            var currentlyRented = rentals.Any(rental =>
                rental.Stav == ApprovedStatus && rental.DatumOd.Date <= start &&
                (!rental.DatumDo.HasValue || rental.DatumDo.Value.Date >= start));
            statuses[bicycle.Id] = currentlyRented ? "prenajaty" : "rezervovany";
        }

        return statuses;
    }
}
