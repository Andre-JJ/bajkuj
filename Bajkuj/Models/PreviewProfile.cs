namespace Bajkuj.Models;

public record PreviewProfile(string FirstName, string LastName, string Email)
{
    public string DisplayName => $"{FirstName} {LastName}";

    public static PreviewProfile ForRole(string role) => role == "admin"
        ? new("Martin", "Novotný", "martin.novotny@example.com")
        : new("Peter", "Kováč", "peter.kovac@example.com");

    public static bool IsActive(HttpRequest request) => request.Cookies["bajkuj-preview"] == "1";
}
