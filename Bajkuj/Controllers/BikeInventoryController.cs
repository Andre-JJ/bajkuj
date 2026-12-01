using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

[Authorize(Roles = RoleSeeder.Roles.Admin)]
[Route("/sprava/bicykle")]
public class BikeInventoryController(ApplicationDbContext db) : Controller
{
    [HttpGet("novy", Name = "inventory-create")]
    public IActionResult Create() => ShowForm(new Bicykel());

    [HttpGet("{id:int}/upravit", Name = "inventory-edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var bike = await db.Bicykle.AsNoTracking().SingleOrDefaultAsync(bike => bike.Id == id, cancellationToken);
        return bike is null ? NotFound() : ShowForm(bike);
    }

    private ViewResult ShowForm(Bicykel bike)
    {
        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = "bicykle";
        return View("~/Views/Admin/bicykel-formular.cshtml", bike);
    }
}
