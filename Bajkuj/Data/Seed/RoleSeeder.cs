using Microsoft.AspNetCore.Identity;

namespace Bajkuj.Data.Seed;

public class RoleSeeder
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }

    public static async Task SeedAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}