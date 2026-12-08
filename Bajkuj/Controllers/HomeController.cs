using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Bajkuj.Data;
using Bajkuj.Localization;
using Bajkuj.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string? culture, string? returnUrl)
    {
        if (culture is not (AppText.Slovak or AppText.English))
            return BadRequest();

        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps
            });

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var bikes = await db.Bicykle.AsNoTracking().OrderBy(bike => bike.CisloBicykla)
            .ToListAsync(cancellationToken);
        ViewData["BikeAvailability"] = await RentalAvailabilityRules.GetCatalogAvailabilityAsync(db,
            bikes, DateTime.Today, DateTime.Today.AddYears(1), DateTime.UtcNow, cancellationToken);
        return View(bikes);
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
