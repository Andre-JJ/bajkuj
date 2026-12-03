using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

[Authorize(Roles = RoleSeeder.Roles.Admin)]
public class AdminController(ApplicationDbContext db) : Controller
{
    [HttpGet("/admin/{section}", Name = "Admin")]
    public async Task<IActionResult> Preview(string section, CancellationToken cancellationToken)
    {
        if (!PrototypeNavigation.Admin.Any(item => item.Section == section))
            return NotFound();

        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = section;

        if (section == "bicykle")
        {
            var bikes = await db.Bicykle.AsNoTracking()
                .OrderBy(bike => bike.CisloBicykla)
                .ToListAsync(cancellationToken);
            return View("~/Views/Shared/_PrototypeBicykle.cshtml", bikes);
        }

        if (section == "index")
        {
            ViewData["TotalBikes"] = await db.Bicykle.CountAsync(cancellationToken);
            ViewData["AvailableBikes"] = await db.Bicykle
                .CountAsync(bike => bike.Stav == "VOLNI", cancellationToken);
            ViewData["RentedBikes"] = await db.Prenajmy
                .Where(rental => rental.Stav == "PRENAJATY")
                .Select(rental => rental.BicykelId)
                .Distinct()
                .CountAsync(cancellationToken);
            ViewData["PendingApprovals"] = await db.Prenajmy
                .CountAsync(rental => rental.Stav == "CAKA", cancellationToken);
        }

        return View($"~/Views/Admin/{section}.cshtml");
    }
}
