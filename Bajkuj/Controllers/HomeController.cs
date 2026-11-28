using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Bajkuj.Models;
using Bajkuj.Localization;
using Microsoft.AspNetCore.Localization;

namespace Bajkuj.Controllers;

public class HomeController : Controller
{
    [HttpPost("/language")]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture, string returnUrl)
    {
        if (culture is not (AppText.Slovak or AppText.English))
            return BadRequest();

        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true,
                HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = Request.IsHttps });

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    public IActionResult Index() =>
        View(PreviewCatalogue.Stock.Where(item => item.AvailableUnits > 0).ToList());

    [HttpGet("/prenajom", Name = "start-rental")]
    public IActionResult StartRental([FromQuery] int bikeId)
    {
        var stock = PreviewCatalogue.Find(bikeId);
        if (stock is null || stock.AvailableUnits == 0)
        {
            TempData["LandingRentalNotice"] = "Tento bicykel už nie je dostupný.";
            return RedirectToAction(nameof(Index), "Home", null, "dostupne-bicykle");
        }

        var rentalUrl = Url.RouteUrl("rent-bike", new { id = stock.Bike.Id })!;
        return PreviewProfile.IsActive(Request)
            ? LocalRedirect(rentalUrl)
            : RedirectToPage("/Account/Register", new { area = "Identity", returnUrl = rentalUrl });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
