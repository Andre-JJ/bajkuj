using Bajkuj.Models;
using Microsoft.AspNetCore.Mvc;

namespace Bajkuj.Controllers;

public class PrototypeController : Controller
{
    [HttpGet("/prototype/{role}/{section}", Name = "prototype")]
    public IActionResult Preview(string role, string section)
    {
        var navigation = role switch
        {
            "admin" => PrototypeNavigation.Admin,
            "user" => PrototypeNavigation.User,
            _ => null
        };

        if (navigation is null || !navigation.Any(item => item.Section == section))
            return NotFound();

        ViewData["PrototypeRole"] = role;
        ViewData["PrototypeSection"] = section;

        if (section == "bicykle")
            return View("~/Views/Shared/_PrototypeBicykle.cshtml", PreviewCatalogue.Stock);

        if (role == "user" && section == "index")
        {
            var today = PreviewCatalogue.Today;
            ViewData["ActiveRentals"] = PreviewCatalogue.Rentals(today).Count(rental => rental.IsActive(today));
        }

        var folder = role == "admin" ? "Admin" : "User";
        return View($"~/Views/{folder}/{section}.cshtml");
    }

    [HttpGet("/bicykle/{id:int}/prenajat", Name = "rent-bike")]
    public IActionResult Rent(int id)
    {
        var stock = PreviewCatalogue.Find(id);
        if (stock is null)
            return NotFound();
        if (stock.AvailableUnits == 0)
        {
            TempData["RentalNotice"] = "Tento bicykel už nie je dostupný.";
            return RedirectToRoute("prototype", new { role = "user", section = "bicykle" });
        }

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        return View("~/Views/User/prenajat.cshtml", new BikeRentalForm(stock.Bike, PreviewCatalogue.Today, RentalTerm.Monthly));
    }

    [HttpGet("/moje-prenajmy", Name = "my-rentals")]
    public IActionResult MyRentals()
    {
        var today = PreviewCatalogue.Today;
        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        ViewData["RentalToday"] = today;
        return View("~/Views/User/moje-prenajmy.cshtml", PreviewCatalogue.Rentals(today));
    }

    [HttpGet("/platba/{id:int}", Name = "rental-payment")]
    public IActionResult Checkout(int id, RentalTerm term = RentalTerm.Monthly)
    {
        if (PreviewCatalogue.Find(id) is not { AvailableUnits: > 0 } stock)
            return NotFound();

        var plan = new BikeRentalForm(stock.Bike, PreviewCatalogue.Today,
            term == RentalTerm.Yearly ? RentalTerm.Yearly : RentalTerm.Monthly);
        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        return View("~/Views/User/platba.cshtml", plan);
    }
}
