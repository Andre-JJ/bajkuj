namespace Bajkuj.Models;

public class Bicykel
{
    public int Id { get; set; }
    public int CisloBicykla { get; set; }
    public string? CisloKluca { get; set; }
    public string? VyrobneCislo { get; set; }
    public string Model { get; set; } = "";
    public string Typ { get; set; } = "";
    public string Stav { get; set; } = "VOLNI";
    public decimal CenaRocne { get; set; }
    public DateTime DatumPridania { get; set; }
    public string? Poznamka { get; set; }
    
    public static bool IsAvailable(Bicykel bike) =>
        bike.Stav.Equals("VOLNI", StringComparison.OrdinalIgnoreCase) ||
        bike.Stav.Equals("DOSTUPNY", StringComparison.OrdinalIgnoreCase);
}