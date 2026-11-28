using Microsoft.AspNetCore.Identity;

namespace Bajkuj.Models;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string Meno { get; set; } = "";
    [PersonalData]
    public string Priezvisko { get; set; } = "";
    public ICollection<Prenajom> Prenajmy { get; set; } = new List<Prenajom>();
}