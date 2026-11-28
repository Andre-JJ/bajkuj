using System.Globalization;
using Bajkuj.Models;
using Microsoft.AspNetCore.Mvc;

namespace Bajkuj.Controllers;

[Route("/sprava/bicykle")]
public class BikeInventoryController : Controller
{
    private static readonly string[] BikeTypes = ["Mestský", "Horský", "Trekingový", "Elektrobicykel"];

    [HttpGet("novy", Name = "inventory-create")]
    public IActionResult Create() => ShowForm(new BikeInventoryForm());

    [HttpGet("{id:int}/upravit", Name = "inventory-edit")]
    public IActionResult Edit(int id)
    {
        if (PreviewCatalogue.Find(id) is not { } stock)
            return NotFound();

        var bike = stock.Bike;
        return ShowForm(new BikeInventoryForm
        {
            Name = bike.Model,
            Type = bike.Typ,
            Status = stock.Status,
            Units = stock.TotalUnits,
            MonthlyPrice = bike.CenaZaMesiac.ToString("0.00", CultureInfo.CurrentCulture),
            YearlyPrice = bike.CenaZaRok.ToString("0.00", CultureInfo.CurrentCulture)
        }, bike);
    }

    private ViewResult ShowForm(BikeInventoryForm form, Bicykel? bike = null)
    {
        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = "bicykle";
        ViewData["BikeId"] = bike?.Id;
        ViewData["PhotoPath"] = bike?.PhotoPath;
        ViewData["BikeTypes"] = BikeTypes;
        return View("~/Views/Admin/bicykel-formular.cshtml", form);
    }
}
