using Microsoft.AspNetCore.Identity;
using Bajkuj.Models;

namespace Bajkuj.Data.Seed;

public class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        await RoleSeeder.SeedAsync(roleManager);   // roles first
        await AdminSeeder.SeedAsync(userManager, config); // then users
    }
}