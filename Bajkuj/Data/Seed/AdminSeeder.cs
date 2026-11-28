using Bajkuj.Models;
using Microsoft.AspNetCore.Identity;

namespace Bajkuj.Data.Seed;

public class AdminSeeder
{
    public static async Task SeedAsync(UserManager<ApplicationUser> userManager, IConfiguration config)
    {
        var meno = config["AdminUser:Meno"] ?? "Admin";
        var priezvisko = config["AdminUser:Priezvisko"] ?? "Admin";
        var email = config["AdminUser:Email"];
        var telefon = config["AdminUser:Telefon"];
        var password = config["AdminUser:Password"];
        
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            return;
        
        if (await userManager.FindByEmailAsync(email) != null)
            return;

        var admin = new ApplicationUser
        {
            Meno = meno,
            Priezvisko = priezvisko,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            PhoneNumber = telefon
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, RoleSeeder.Roles.Admin);
    }
}