namespace Bajkuj.Models;

public class SpravaKonverzacie
{
    public int Id { get; set; }
    public int KonverzaciaId { get; set; }
    public Konverzacia Konverzacia { get; set; } = null!;
    public string OdosielatelId { get; set; } = "";
    public ApplicationUser Odosielatel { get; set; } = null!;
    public string Text { get; set; } = "";
    public DateTime DatumOdoslania { get; set; }
}
