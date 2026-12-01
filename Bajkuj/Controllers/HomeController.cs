using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Bajkuj.Data;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await db.Bicykle.AsNoTracking().OrderBy(bike => bike.CisloBicykla)
            .ToListAsync(cancellationToken));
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
