namespace Bajkuj.Models;

public class Konverzacia
{
    public int Id { get; set; }
    public string Nazov { get; set; } = "";
    public string UserId { get; set; } = "";
    public ApplicationUser Pouzivatel { get; set; } = null!;
    public DateTime DatumVytvorenia { get; set; }
    public ICollection<SpravaKonverzacie> Spravy { get; set; } = new List<SpravaKonverzacie>();
}
