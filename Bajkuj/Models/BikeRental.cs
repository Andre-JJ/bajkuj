namespace Bajkuj.Models;

public record BikeRental(long Id, int BikeId, string BikeModel, DateOnly StartDate, DateOnly ReturnDate,
    decimal Price, RentalTerm Term, bool PaymentPending = false, DateOnly? CancelledOn = null, bool IsTestRental = false)
{
    public bool IsActive(DateOnly date) => !PaymentPending && CancelledOn is null && StartDate <= date && ReturnDate > date;
}

public enum RentalTerm
{
    LegacyDaily,
    Monthly,
    Yearly
}

public record BikeRentalForm(Bicykel Bike, DateOnly StartDate, RentalTerm Term)
{
    public DateOnly ReturnDate => Term == RentalTerm.Yearly ? StartDate.AddYears(1) : StartDate.AddMonths(1);
    public decimal Price => Term == RentalTerm.Yearly ? Bike.CenaZaRok : Bike.CenaZaMesiac;
}
