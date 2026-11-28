using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bajkuj.Areas.Identity.Pages.Account;

public class AccountPreviewPage : PageModel
{
    public AccountInput Input { get; } = new();

    public string ReturnUrl
    {
        get
        {
            var requested = Request.Query["returnUrl"].ToString();
            return Url.IsLocalUrl(requested) ? Url.Content(requested)
                : Url.RouteUrl("prototype", new { area = "", role = "user", section = "index" })!;
        }
    }

    public class AccountInput
    {
        [Required, StringLength(80), Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        [Required, StringLength(80), Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [Required, EmailAddress]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = "";

        public bool RememberMe { get; set; }
        public string? Code { get; set; }
    }
}
