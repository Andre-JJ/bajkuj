using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

[Authorize(Roles = RoleSeeder.Roles.Admin)]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private const string SettingsSection = "nastavenia";
    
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

        return View($"~/Views/Admin/{section}.cshtml");
    }

    [HttpPost("/admin/pridat-admina", Name = "CreateAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAdmin(CreateAdminViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["AdminError"] = "Skontrolujte zadané údaje.";
            return RedirectToRoute("Admin", new { section = SettingsSection });
        }
        
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Meno = model.Meno,
            Priezvisko = model.Priezvisko,
            EmailConfirmed = true
        };

        var create = await userManager.CreateAsync(user, model.Password);
        
        if (!create.Succeeded)
        {
            var duplicate = create.Errors.Any(e =>
                e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName));

            TempData["AdminError"] = duplicate
                ? "Účet s týmto e-mailom už existuje."
                : "Administrátora sa nepodarilo vytvoriť. Skontrolujte údaje a skúste znova.";

            return RedirectToRoute("Admin", new { section = SettingsSection });
        }
        
        var addRole = await userManager.AddToRoleAsync(user, RoleSeeder.Roles.Admin);
        if (!addRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            TempData["AdminError"] = "Nepodarilo sa priradiť rolu administrátora.";
            return RedirectToRoute("Admin", new { section = SettingsSection });
        }
        
        TempData["AdminSuccess"] = "Administrátor bol vytvorený.";
        return RedirectToRoute("Admin", new { section = SettingsSection });
    }
}