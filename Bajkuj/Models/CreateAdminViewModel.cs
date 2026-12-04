using System.ComponentModel.DataAnnotations;

namespace Bajkuj.Models;

public class CreateAdminViewModel
{
    [Required, MaxLength(100)]
    public string Meno { get; set; } = "";

    [Required, MaxLength(100)]
    public string Priezvisko { get; set; } = "";

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    [Required, RegularExpression(@"^\+421[0-9]{9}$")]
    public string PhoneNumber { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password)), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}