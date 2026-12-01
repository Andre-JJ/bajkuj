using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

[Authorize]
public class PrototypeController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    internal static bool IsAvailable(Bicykel bike) =>
        bike.Stav.Equals("VOLNI", StringComparison.OrdinalIgnoreCase) ||
        bike.Stav.Equals("dostupny", StringComparison.OrdinalIgnoreCase);

    [HttpGet("/prototype/{role}/{section}", Name = "prototype")]
    public async Task<IActionResult> Preview(string role, string section, CancellationToken cancellationToken)
    {
        var navigation = role switch
        {
            "admin" => PrototypeNavigation.Admin,
            "user" => PrototypeNavigation.User,
            _ => null
        };

        if (navigation is null || !navigation.Any(item => item.Section == section))
            return NotFound();

        if (role == "admin" && !User.IsInRole(RoleSeeder.Roles.Admin))
            return Forbid();

        ViewData["PrototypeRole"] = role;
        ViewData["PrototypeSection"] = section;

        if (section == "bicykle")
        {
            var bikes = await db.Bicykle.AsNoTracking().OrderBy(bike => bike.CisloBicykla)
                .ToListAsync(cancellationToken);
            return View("~/Views/Shared/_PrototypeBicykle.cshtml", bikes);
        }

        if (role == "user" && section == "index")
        {
            var userId = users.GetUserId(User);
            var today = DateTime.Today;
            ViewData["ActiveRentals"] = await db.Prenajmy.CountAsync(rental =>
                rental.UserId == userId && rental.DatumOd <= today &&
                (rental.DatumDo == null || rental.DatumDo > today), cancellationToken);
        }

        var folder = role == "admin" ? "Admin" : "User";
        return View($"~/Views/{folder}/{section}.cshtml");
    }

    [HttpGet("/bicykle/{id:int}/prenajat", Name = "rent-bike")]
    public Task<IActionResult> Rent(int id, DateTime? startDate, CancellationToken cancellationToken) =>
        ShowRentalPreview(id, startDate, "prenajat", cancellationToken);

    [HttpGet("/prenajat", Name = "start-rental")]
    public IActionResult StartRental(int bikeId) => RedirectToRoute("rent-bike", new { id = bikeId });

    [HttpGet("/bicykle/{id:int}/platba", Name = "rental-payment")]
    public Task<IActionResult> Checkout(int id, DateTime? startDate, CancellationToken cancellationToken) =>
        ShowRentalPreview(id, startDate, "platba", cancellationToken);

    [HttpGet("/moje-prenajmy", Name = "my-rentals")]
    public async Task<IActionResult> MyRentals(CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        var rentals = await db.Prenajmy.AsNoTracking().Where(rental => rental.UserId == userId)
            .Include(rental => rental.Bicykel).OrderByDescending(rental => rental.DatumOd)
            .ToListAsync(cancellationToken);

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        return View("~/Views/User/moje-prenajmy.cshtml", rentals);
    }

    private async Task<IActionResult> ShowRentalPreview(int id, DateTime? startDate, string view,
        CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var start = startDate?.Date ?? today;
        if (!ModelState.IsValid || start < today || start.Year >= DateTime.MaxValue.Year)
            return BadRequest();

        var bike = await db.Bicykle.AsNoTracking().SingleOrDefaultAsync(bike => bike.Id == id, cancellationToken);
        if (bike is null)
            return NotFound();

        if (!IsAvailable(bike))
        {
            TempData["RentalNotice"] = "Tento bicykel už nie je dostupný.";
            return RedirectToRoute("prototype", new { role = "user", section = "bicykle" });
        }

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        return View($"~/Views/User/{view}.cshtml", new Prenajom
        {
            BicykelId = bike.Id,
            Bicykel = bike,
            DatumOd = start,
            DatumDo = start.AddYears(1),
            CelkovaCena = bike.CenaRocne
        });
    }
}
