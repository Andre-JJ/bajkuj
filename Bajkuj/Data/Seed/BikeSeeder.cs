using Bajkuj.Models;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Data.Seed;

public class BikeSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Bicykle.AnyAsync())
            return;
        
        var dir = Path.Combine(AppContext.BaseDirectory, "Data", "Seed");
        var path = Path.Combine(dir, "bikes_seed.csv");
        if (!File.Exists(path))
            path = Path.Combine(dir, "bikes_seed.example.csv");
        
        var now = DateTime.UtcNow;
        
        var bicykle = File.ReadLines(path)
            .Skip(1)
            .Select(l => l.Split(','))
            .Select(c => new Bicykel
            {
                CisloBicykla = int.Parse(c[0]),
                CisloKluca   = string.IsNullOrWhiteSpace(c[1]) ? null : c[1],
                VyrobneCislo = string.IsNullOrWhiteSpace(c[2]) ? null : c[2],
                Poznamka     = string.IsNullOrWhiteSpace(c[3]) ? null : c[3],
                Model        = "",
                Typ          = "",
                Stav         = "VOLNI",
                CenaRocne    = 30m,
                DatumPridania = now
            })
            .ToList();

        db.Bicykle.AddRange(bicykle);
        await db.SaveChangesAsync();
    }
}