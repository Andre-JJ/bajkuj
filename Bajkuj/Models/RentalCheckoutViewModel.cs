using System.ComponentModel.DataAnnotations;

namespace Bajkuj.Models;

public sealed class RentalCheckoutViewModel
{
    [Range(1, int.MaxValue)]
    public int BicykelId { get; set; }

    [Required]
    public DateTime DatumOd { get; set; }

    public DateTime DatumDo => DatumOd.AddYears(1);
}
