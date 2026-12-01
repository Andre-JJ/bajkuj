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
        var db = services.GetRequiredService<ApplicationDbContext>();

        await RoleSeeder.SeedAsync(roleManager);
        await AdminSeeder.SeedAsync(userManager, config);
        await BikeSeeder.SeedAsync(db);
    }
}