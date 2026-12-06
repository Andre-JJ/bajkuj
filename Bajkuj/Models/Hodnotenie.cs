namespace Bajkuj.Models;

public class Hodnotenie
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser Pouzivatel { get; set; } = null!;
    public string Tema { get; set; } = "";
    public int Rating { get; set; }
    public string Komentar { get; set; } = "";
    public DateTime DatumOdoslania { get; set; }
}
