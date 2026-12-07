using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Bajkuj.Models;

namespace Bajkuj.Services;

public sealed class ContractDraftService(IWebHostEnvironment environment)
{
    private const string TemplateFileName = "ŽB_zmluva_bajkuj_draft.rtf";
    private static readonly CultureInfo SlovakCulture = CultureInfo.GetCultureInfo("sk-SK");
    private readonly string privateDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "contracts");

    public async Task<string> GenerateAndStoreAsync(Zmluva contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contract);
        if (contract.Id <= 0 || contract.Prenajom?.Bicykel is null || contract.Prenajom.User is null)
            throw new InvalidOperationException("The persisted contract must include its rental, bicycle, and user.");

        var templatePath = Path.Combine(environment.ContentRootPath, "Templates", TemplateFileName);
        var document = await File.ReadAllTextAsync(templatePath, cancellationToken);
        var rental = contract.Prenajom;
        var user = rental.User;
        var bike = rental.Bicykel;
        var tenantName = string.Join(" ", new[] { user.Meno, user.Priezvisko }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
        if (string.IsNullOrWhiteSpace(tenantName))
            tenantName = "—";
        var tenantContact = string.Join(", ", new[] { user.Email, user.PhoneNumber }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
        if (string.IsNullOrWhiteSpace(tenantContact))
            tenantContact = "Kontakt nie je evidovaný";
        var bicycleDescription = string.Join(" · ", new[]
        {
            string.IsNullOrWhiteSpace(bike.Model) ? null : bike.Model,
            $"BK-{bike.CisloBicykla:D3} (evidenčné číslo {bike.CisloBicykla})"
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var rentalStatus = rental.Stav switch
        {
            RentalAvailabilityRules.PendingStatus => "Čaká na schválenie",
            RentalAvailabilityRules.ApprovedStatus => "Schválený",
            RentalAvailabilityRules.RejectedStatus => "Zamietnutý",
            _ => string.IsNullOrWhiteSpace(contract.Stav) ? "—" : contract.Stav
        };
        var contractIdentifier = string.IsNullOrWhiteSpace(contract.CisloZmluvy)
            ? $"ZML-{DateTime.UtcNow.Year}-{contract.Id}"
            : contract.CisloZmluvy;

        var replacements = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["[[INTERNAL_CONTRACT_ID]]"] = contractIdentifier,
            ["[[PROVIDER]]"] = "Bajkuj v meste; právna identita: [VYŽADUJE POTVRDENIE]",
            ["[[TENANT_NAME]]"] = tenantName,
            ["[[TENANT_CONTACT]]"] = tenantContact,
            ["[[BICYCLE_DESCRIPTION]]"] = bicycleDescription,
            ["[[RENTAL_START]]"] = rental.DatumOd.ToString("d. MMMM yyyy", SlovakCulture),
            ["[[RENTAL_END]]"] = rental.DatumDo?.ToString("d. MMMM yyyy", SlovakCulture) ?? "—",
            ["[[ANNUAL_PRICE]]"] = bike.CenaRocne.ToString("N2", SlovakCulture) + " €",
            ["[[RENTAL_STATUS]]"] = rentalStatus
        };

        foreach (var (token, value) in replacements)
            document = document.Replace(token, EscapeRtf(value), StringComparison.Ordinal);

        if (Regex.IsMatch(document, @"\[\[[A-Z_]+\]\]", RegexOptions.CultureInvariant))
            throw new InvalidOperationException("The contract template contains an unknown data placeholder.");

        Directory.CreateDirectory(privateDirectory);
        var storageKey = $"contract-{contract.Id}.rtf";
        var path = GetSafePath(storageKey);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporaryPath, document, new UTF8Encoding(false), cancellationToken);
            File.Move(temporaryPath, path, overwrite: true);
            return storageKey;
        }
        catch
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            throw;
        }
    }

    public FileStream OpenRead(string storageKey) =>
        new(GetSafePath(storageKey), FileMode.Open, FileAccess.Read, FileShare.Read);

    public void TryDelete(string? storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            return;

        try
        {
            var path = GetSafePath(storageKey);
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (ArgumentException)
        {
            // Ignore invalid storage keys while cleaning up a failed checkout.
        }
        catch (InvalidOperationException)
        {
            // Ignore invalid storage keys while cleaning up a failed checkout.
        }
    }

    private string GetSafePath(string storageKey)
    {
        if (!Regex.IsMatch(storageKey, @"^contract-[0-9]+\.rtf$", RegexOptions.CultureInvariant))
            throw new ArgumentException("Invalid contract document key.", nameof(storageKey));

        var root = Path.GetFullPath(privateDirectory);
        var path = Path.GetFullPath(Path.Combine(root, storageKey));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid contract document key.", nameof(storageKey));

        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        if (path.StartsWith(webRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Contract files must be stored outside the public web root.");

        return path;
    }

    private static string EscapeRtf(string value)
    {
        var escaped = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            switch (character)
            {
                case '\\': escaped.Append(@"\\"); break;
                case '{': escaped.Append(@"\{"); break;
                case '}': escaped.Append(@"\}"); break;
                case '\r': break;
                case '\n': escaped.Append(@"\line "); break;
                default:
                    if (character is >= ' ' and <= '~')
                        escaped.Append(character);
                    else
                        escaped.Append(@"\u").Append(unchecked((short)character)).Append('?');
                    break;
            }
        }

        return escaped.ToString();
    }
}
