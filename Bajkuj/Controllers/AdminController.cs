using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Bajkuj.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static Bajkuj.Localization.AppText;

namespace Bajkuj.Controllers;

[Authorize(Roles = RoleSeeder.Roles.Admin)]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
    ContractDraftService contractDrafts) : Controller
{
    private const string SettingsSection = "nastavenia";

    [HttpGet("/admin/{section}", Name = "Admin")]
    public async Task<IActionResult> Preview(string section, int? conversationId,
        CancellationToken cancellationToken)
    {
        if (!PrototypeNavigation.Admin.Any(item => item.Section == section))
            return NotFound();

        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = section;

        if (section == "bicykle")
        {
            var bikes = await db.Bicykle.AsNoTracking()
                .OrderBy(bike => bike.CisloBicykla)
                .ToListAsync(cancellationToken);
            ViewData["BikeAvailability"] = await RentalAvailabilityRules.GetCatalogAvailabilityAsync(db,
                bikes, DateTime.Today, DateTime.Today.AddYears(1), DateTime.UtcNow, cancellationToken);
            return View("~/Views/Shared/_PrototypeBicykle.cshtml", bikes);
        }

        if (section == "index")
        {
            ViewData["UpcomingContracts"] = await GetUpcomingContractsAsync(cancellationToken);
            ViewData["TotalBikes"] = await db.Bicykle.CountAsync(cancellationToken);
            var availabilityStart = DateTime.Today;
            var availabilityEnd = availabilityStart.AddYears(1);
            var bikes = await db.Bicykle.AsNoTracking().ToListAsync(cancellationToken);
            var bikeAvailability = await RentalAvailabilityRules.GetCatalogAvailabilityAsync(db, bikes,
                availabilityStart, availabilityEnd, DateTime.UtcNow, cancellationToken);
            ViewData["AvailableBikes"] = bikeAvailability.Values.Count(status => status == "dostupny");
            ViewData["RentedBikes"] = bikeAvailability.Values.Count(status => status == "prenajaty");
            ViewData["PendingApprovals"] = await db.Prenajmy
                .CountAsync(rental => rental.Stav == "CAKA", cancellationToken);

            var recentActivities = await GetActivitiesAsync(5, cancellationToken);
            return View("~/Views/Admin/index.cshtml", recentActivities);
        }

        if (section == "aktivita")
        {
            var activities = await GetActivitiesAsync(null, cancellationToken);
            return View("~/Views/Admin/aktivita.cshtml", activities);
        }

        if (section == "prehlady")
        {
            var today = DateTime.Today;
            ViewData["ActiveRentals"] = await db.Prenajmy
                .CountAsync(rental => rental.Stav == RentalAvailabilityRules.ApprovedStatus &&
                    rental.DatumOd < today.AddDays(1) &&
                    (!rental.DatumDo.HasValue || rental.DatumDo.Value >= today), cancellationToken);
            // No payment records or confirmed paid status are available to count safely.
            ViewData["PaidPayments"] = 0m;
            ViewData["OpenServices"] = await db.Servisy
                .CountAsync(service => service.Stav == "Čaká na schválenie" || service.Stav == "V riešení",
                    cancellationToken);

            var contractGroups = await db.Zmluvy.AsNoTracking()
                .GroupBy(contract => contract.Stav ?? "")
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .OrderBy(group => group.Status)
                .ToListAsync(cancellationToken);
            var contractStatusCounts = contractGroups
                .Select(group => new KeyValuePair<string, int>(group.Status, group.Count))
                .ToList();

            return View("~/Views/Admin/prehlady.cshtml", contractStatusCounts);
        }

        if (section == "zmluvy")
        {
            ViewData["RentalDecisionSuccess"] = TempData["RentalDecisionSuccess"];
            ViewData["RentalDecisionError"] = TempData["RentalDecisionError"];
            var contracts = await db.Zmluvy.AsNoTracking()
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.User)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.Bicykel)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.Platby)
                .OrderByDescending(contract => contract.DatumPodpisu)
                .ToListAsync(cancellationToken);
            return View("~/Views/Admin/zmluvy.cshtml", contracts);
        }

        if (section == "najomcovia")
        {
            var tenants = await db.Users.AsNoTracking()
                .Where(user => user.Prenajmy.Any())
                .Include(user => user.Prenajmy).ThenInclude(rental => rental.Bicykel)
                .Include(user => user.Prenajmy).ThenInclude(rental => rental.Zmluva)
                .OrderBy(user => user.Priezvisko)
                .ThenBy(user => user.Meno)
                .ToListAsync(cancellationToken);

            return View("~/Views/Admin/najomcovia.cshtml", tenants);
        }

        if (section == "crm")
        {
            var userRoleIdQuery = db.Roles.AsNoTracking()
                .Where(role => role.Name == RoleSeeder.Roles.User)
                .Select(role => role.Id);
            var contacts = await db.Users.AsNoTracking()
                .Where(user => user.Prenajmy.Any() || db.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id && userRoleIdQuery.Contains(userRole.RoleId)))
                .Include(user => user.Prenajmy).ThenInclude(rental => rental.Bicykel)
                .Include(user => user.Prenajmy).ThenInclude(rental => rental.Zmluva)
                .OrderBy(user => user.Priezvisko)
                .ThenBy(user => user.Meno)
                .ToListAsync(cancellationToken);

            return View("~/Views/Admin/crm.cshtml", contacts);
        }

        if (section == "platby")
        {
            var payments = await db.Platby.AsNoTracking()
                .Include(payment => payment.Prenajom).ThenInclude(rental => rental.User)
                .Include(payment => payment.Prenajom).ThenInclude(rental => rental.Zmluva)
                .Include(payment => payment.Prenajom).ThenInclude(rental => rental.Bicykel)
                .OrderByDescending(payment => payment.DatumPlatby)
                .ThenByDescending(payment => payment.Id)
                .ToListAsync(cancellationToken);
            return View("~/Views/Admin/platby.cshtml", payments);
        }

        if (section == "zaujemcovia")
        {
            var userRoleIdQuery = db.Roles.AsNoTracking()
                .Where(role => role.Name == RoleSeeder.Roles.User)
                .Select(role => role.Id);
            var applicants = await db.Users.AsNoTracking()
                .Where(user => user.Prenajmy.Any() || db.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id && userRoleIdQuery.Contains(userRole.RoleId)))
                .OrderBy(user => user.Priezvisko)
                .ThenBy(user => user.Meno)
                .ToListAsync(cancellationToken);

            var applicantIds = applicants.Select(applicant => applicant.Id).ToArray();
            var contractRows = applicantIds.Length == 0
                ? []
                : await db.Zmluvy.AsNoTracking()
                    .Where(contract => applicantIds.Contains(contract.Prenajom.UserId))
                    .Select(contract => new
                    {
                        contract.Id,
                        contract.CisloZmluvy,
                        contract.Stav,
                        contract.DatumPodpisu,
                        TenantKey = contract.Prenajom.UserId,
                        Tenant = (contract.Prenajom.User.Meno + " " + contract.Prenajom.User.Priezvisko).Trim(),
                        contract.Prenajom.Bicykel.CisloBicykla
                    })
                    .ToListAsync(cancellationToken);

            var contracts = contractRows.Select(contract => new PrototypeContract(
                string.IsNullOrWhiteSpace(contract.CisloZmluvy)
                    ? $"Zmluva #{contract.Id}"
                    : contract.CisloZmluvy,
                null,
                contract.Tenant,
                $"BK-{contract.CisloBicykla:D3}",
                contract.DatumPodpisu is DateTime signed
                    ? DateOnly.FromDateTime(signed)
                    : null,
                contract.DatumPodpisu is DateTime signedDate
                    ? DateOnly.FromDateTime(signedDate.AddYears(1))
                    : null,
                contract.Stav ?? "—")
            {
                TenantKey = contract.TenantKey
            }).ToList();

            ViewData["Applicants"] = applicants;
            return View("~/Views/Admin/zaujemcovia.cshtml", contracts);
        }

        if (section == "servis")
        {
            var services = await db.Servisy.AsNoTracking()
                .Include(service => service.Bicykel)
                .Include(service => service.User)
                .OrderByDescending(service => service.Id)
                .ToListAsync(cancellationToken);
            ViewData["ServiceDecisionSuccess"] = TempData["ServiceDecisionSuccess"];
            ViewData["ServiceDecisionError"] = TempData["ServiceDecisionError"];
            return View("~/Views/Admin/servis.cshtml", services);
        }

        if (section == "komunikacia")
        {
            var conversations = await db.Konverzacie.AsNoTracking()
                .Include(conversation => conversation.Pouzivatel)
                .Include(conversation => conversation.Spravy).ThenInclude(message => message.Odosielatel)
                .ToListAsync(cancellationToken);

            ViewData["SelectedConversationId"] = conversationId;
            ViewData["CommunicationSuccess"] = TempData["CommunicationSuccess"];
            ViewData["CommunicationError"] = TempData["CommunicationError"];
            return View("~/Views/Admin/komunikacia.cshtml", OrderConversations(conversations));
        }

        if (section == "spatna-vazba")
        {
            var feedback = await db.Hodnotenia.AsNoTracking()
                .Include(entry => entry.Pouzivatel)
                .OrderByDescending(entry => entry.DatumOdoslania)
                .ThenByDescending(entry => entry.Id)
                .ToListAsync(cancellationToken);
            return View("~/Views/Admin/spatna-vazba.cshtml", feedback);
        }

        return View($"~/Views/Admin/{section}.cshtml");
    }

    [HttpPost("/admin/zmluvy/{id:int}/rozhodnutie", Name = "AdminDecideRentalContract")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideRentalContract(int id, string? decision,
        CancellationToken cancellationToken)
    {
        if (decision is not ("approve" or "reject"))
            return BadRequest();

        var target = await db.Zmluvy.AsNoTracking()
            .Where(contract => contract.Id == id)
            .Select(contract => new { contract.Prenajom.BicykelId })
            .SingleOrDefaultAsync(cancellationToken);
        if (target is null)
            return NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,
            cancellationToken);
        Zmluva? contractToRestore = null;
        string? originalRentalStatus = null;
        string? originalContractStatus = null;
        try
        {
            var lockedBicycles = await db.Bicykle
                .FromSqlInterpolated($"SELECT * FROM `Bicykle` WHERE `Id` = {target.BicykelId} FOR UPDATE")
                .ToListAsync(cancellationToken);
            if (lockedBicycles.Count == 0)
                return NotFound();

            contractToRestore = await db.Zmluvy
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.User)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.Bicykel)
                .SingleOrDefaultAsync(contract => contract.Id == id, cancellationToken);
            if (contractToRestore is null)
                return NotFound();

            var rental = contractToRestore.Prenajom;
            originalRentalStatus = rental.Stav;
            originalContractStatus = contractToRestore.Stav;
            if (rental.Stav != RentalAvailabilityRules.PendingStatus || contractToRestore.Stav is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["RentalDecisionError"] = T("Tento prenájom už bol spracovaný.");
                return RedirectToRoute("Admin", new { section = "zmluvy" });
            }

            if (decision == "approve")
            {
                var end = rental.DatumDo ?? rental.DatumOd.AddYears(1);
                var conflicts = RentalAvailabilityRules.BlockingRentals(db, rental.DatumOd, end,
                    DateTime.UtcNow);
                if (await conflicts.AnyAsync(item => item.BicykelId == rental.BicykelId && item.Id != rental.Id,
                        cancellationToken))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    TempData["RentalDecisionError"] = T("Termín už nie je dostupný.");
                    return RedirectToRoute("Admin", new { section = "zmluvy" });
                }

                rental.Stav = RentalAvailabilityRules.ApprovedStatus;
                contractToRestore.Stav = "Schválená";
            }
            else
            {
                rental.Stav = RentalAvailabilityRules.RejectedStatus;
                contractToRestore.Stav = "Zamietnutá";
            }

            await db.SaveChangesAsync(cancellationToken);
            contractToRestore.DokumentUrl = await contractDrafts.GenerateAndStoreAsync(contractToRestore,
                cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            TempData["RentalDecisionSuccess"] = T(decision == "approve"
                ? "Prenájom bol schválený. Schválenie nie je podpisom zmluvy."
                : "Prenájom bol zamietnutý.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            if (contractToRestore is not null && originalRentalStatus is not null)
            {
                contractToRestore.Prenajom.Stav = originalRentalStatus;
                contractToRestore.Stav = originalContractStatus;
                try
                {
                    if (!string.IsNullOrWhiteSpace(contractToRestore.DokumentUrl))
                        await contractDrafts.GenerateAndStoreAsync(contractToRestore, CancellationToken.None);
                }
                catch
                {
                    // Preserve the original transaction failure; the authorized download remains available.
                }
            }
            throw;
        }

        return RedirectToRoute("Admin", new { section = "zmluvy" });
    }

    [HttpPost("/admin/servis/{id:int}/rozhodnutie")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideService(int id, string? decision, string? response,
        CancellationToken cancellationToken)
    {
        if (decision is not ("approve" or "reject"))
            return BadRequest();

        var service = await db.Servisy.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (service is null)
            return NotFound();

        if (service.Stav != "Čaká na schválenie")
        {
            TempData["ServiceDecisionError"] = T("Túto požiadavku už nie je možné rozhodnúť.");
            return RedirectToRoute("Admin", new { section = "servis" });
        }

        if (string.IsNullOrWhiteSpace(response))
        {
            TempData["ServiceDecisionError"] = T("Vysvetlenie rozhodnutia je povinné.");
            return RedirectToRoute("Admin", new { section = "servis" });
        }

        service.Stav = decision == "approve" ? "V riešení" : "Zamietnutá";
        service.SpravaAdmina = response.Trim();
        service.DatumRozhodnutia = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        TempData["ServiceDecisionSuccess"] = T(decision == "approve"
            ? "Servisná požiadavka bola schválená."
            : "Servisná požiadavka bola zamietnutá.");
        return RedirectToRoute("Admin", new { section = "servis" });
    }

    [HttpGet("/admin/komunikacia/nova", Name = "AdminNewConversation")]
    public async Task<IActionResult> NewConversation(CancellationToken cancellationToken)
    {
        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = "komunikacia";
        ViewData["ConversationRecipients"] = await GetEligibleConversationRecipients()
            .OrderBy(user => user.Priezvisko)
            .ThenBy(user => user.Meno)
            .ToListAsync(cancellationToken);

        return View("~/Views/Admin/komunikacia-nova.cshtml", new AdminNewConversationViewModel());
    }

    [HttpPost("/admin/komunikacia/nova", Name = "SubmitAdminConversation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateConversation(AdminNewConversationViewModel model,
        CancellationToken cancellationToken)
    {
        var senderId = userManager.GetUserId(User);
        if (senderId is null)
            return Forbid();

        ViewData["PrototypeRole"] = "admin";
        ViewData["PrototypeSection"] = "komunikacia";

        if (string.IsNullOrWhiteSpace(model.Nazov))
            ModelState.AddModelError(nameof(model.Nazov), T("Zadajte názov konverzácie."));
        else if (model.Nazov.Trim().Length > 160)
            ModelState.AddModelError(nameof(model.Nazov), T("Názov konverzácie môže mať najviac 160 znakov."));

        ValidateAdminMessageInput(model.Text, ModelState);

        var recipientId = string.IsNullOrWhiteSpace(model.RecipientId)
            ? null
            : await GetEligibleConversationRecipients()
                .Where(user => user.Id == model.RecipientId)
                .Select(user => user.Id)
                .SingleOrDefaultAsync(cancellationToken);
        if (recipientId is null)
            ModelState.AddModelError(nameof(model.RecipientId), T("Vyberte platného príjemcu."));

        if (!ModelState.IsValid)
        {
            ViewData["ConversationRecipients"] = await GetEligibleConversationRecipients()
                .OrderBy(user => user.Priezvisko)
                .ThenBy(user => user.Meno)
                .ToListAsync(cancellationToken);
            return View("~/Views/Admin/komunikacia-nova.cshtml", model);
        }

        var now = DateTime.UtcNow;
        var conversation = new Konverzacia
        {
            Nazov = model.Nazov!.Trim(),
            UserId = recipientId!,
            DatumVytvorenia = now,
            Spravy =
            [
                new SpravaKonverzacie
                {
                    OdosielatelId = senderId,
                    Text = model.Text!.Trim(),
                    DatumOdoslania = now
                }
            ]
        };

        db.Konverzacie.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);

        TempData["CommunicationSuccess"] = T("Konverzácia bola vytvorená.");
        return RedirectToRoute("Admin", new { section = "komunikacia", conversationId = conversation.Id });
    }

    [HttpPost("/admin/komunikacia/{id:int}/odpoved", Name = "AdminReplyToConversation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReplyToConversation(int id, ReplyToConversationViewModel model,
        CancellationToken cancellationToken)
    {
        var senderId = userManager.GetUserId(User);
        if (senderId is null)
            return Forbid();

        var conversation = await db.Konverzacie
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (conversation is null)
            return NotFound();

        if (!ValidateAdminMessageInput(model.Text, ModelState))
        {
            TempData["CommunicationError"] = T(ModelState[nameof(model.Text)]!.Errors[0].ErrorMessage);
            return RedirectToRoute("Admin", new { section = "komunikacia", conversationId = id });
        }

        db.SpravyKonverzacie.Add(new SpravaKonverzacie
        {
            KonverzaciaId = conversation.Id,
            OdosielatelId = senderId,
            Text = model.Text!.Trim(),
            DatumOdoslania = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        TempData["CommunicationSuccess"] = T("Odpoveď bola odoslaná.");
        return RedirectToRoute("Admin", new { section = "komunikacia", conversationId = conversation.Id });
    }

    private static List<Konverzacia> OrderConversations(List<Konverzacia> conversations) =>
        conversations
            .OrderByDescending(conversation => conversation.Spravy
                .Select(message => message.DatumOdoslania)
                .DefaultIfEmpty(conversation.DatumVytvorenia)
                .Max())
            .ThenByDescending(conversation => conversation.Id)
            .ToList();

    private IQueryable<ApplicationUser> GetEligibleConversationRecipients()
    {
        var userRoleIdQuery = db.Roles.AsNoTracking()
            .Where(role => role.Name == RoleSeeder.Roles.User)
            .Select(role => role.Id);
        return db.Users.AsNoTracking()
            .Where(user => db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && userRoleIdQuery.Contains(userRole.RoleId)));
    }

    private static bool ValidateAdminMessageInput(string? text,
        Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            modelState.AddModelError(nameof(ReplyToConversationViewModel.Text), T("Zadajte správu."));
            return false;
        }

        if (text.Trim().Length > 10000)
        {
            modelState.AddModelError(nameof(ReplyToConversationViewModel.Text), T("Správa môže mať najviac 10 000 znakov."));
            return false;
        }

        return true;
    }

    [HttpGet("/admin/zmluvy/{id:int}/dokument", Name = "AdminContractDocument")]
    public async Task<IActionResult> DownloadContractDocument(int id, CancellationToken cancellationToken)
    {
        var contract = await db.Zmluvy.AsNoTracking()
            .Include(item => item.Prenajom).ThenInclude(rental => rental.User)
            .Include(item => item.Prenajom).ThenInclude(rental => rental.Bicykel)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (contract is null || string.IsNullOrWhiteSpace(contract.DokumentUrl))
            return NotFound();

        try
        {
            var refreshedKey = await contractDrafts.GenerateAndStoreAsync(contract, cancellationToken);
            return File(contractDrafts.OpenRead(refreshedKey), "application/rtf",
                $"Zmluva-{contract.Id}-navrh.rtf");
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
    }

    [HttpPost("/admin/pridat-admina", Name = "CreateAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAdmin(CreateAdminViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["AdminError"] = "Skontrolujte zadané údaje.";
            return RedirectToRoute("Admin", new { section = SettingsSection });
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Meno = model.Meno,
            Priezvisko = model.Priezvisko,
            EmailConfirmed = true
        };

        var create = await userManager.CreateAsync(user, model.Password);

        if (!create.Succeeded)
        {
            var duplicate = create.Errors.Any(e =>
                e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName));

            TempData["AdminError"] = duplicate
                ? "Účet s týmto e-mailom už existuje."
                : "Administrátora sa nepodarilo vytvoriť. Skontrolujte údaje a skúste znova.";

            return RedirectToRoute("Admin", new { section = SettingsSection });
        }

        var addRole = await userManager.AddToRoleAsync(user, RoleSeeder.Roles.Admin);
        if (!addRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            TempData["AdminError"] = "Nepodarilo sa priradiť rolu administrátora.";
            return RedirectToRoute("Admin", new { section = SettingsSection });
        }

        TempData["AdminSuccess"] = "Administrátor bol vytvorený.";
        return RedirectToRoute("Admin", new { section = SettingsSection });
    }

    private async Task<IReadOnlyList<UpcomingContractViewModel>> GetUpcomingContractsAsync(
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var oldestSigningDate = DateTime.Today.AddYears(-1);
        var candidates = await db.Zmluvy.AsNoTracking()
            .Where(contract => contract.DatumPodpisu.HasValue && contract.DatumPodpisu.Value >= oldestSigningDate)
            .Select(contract => new
            {
                contract.Id,
                contract.CisloZmluvy,
                SigningDate = contract.DatumPodpisu!.Value,
                FirstName = contract.Prenajom.User.Meno,
                LastName = contract.Prenajom.User.Priezvisko,
                contract.Prenajom.User.Email,
                contract.Prenajom.Bicykel.Model,
                contract.Prenajom.Bicykel.CisloBicykla
            })
            .ToListAsync(cancellationToken);

        return candidates
            .Select(contract => new UpcomingContractViewModel(
                string.IsNullOrWhiteSpace(contract.CisloZmluvy)
                    ? $"Zmluva #{contract.Id}"
                    : contract.CisloZmluvy,
                FormatTenantName(contract.FirstName, contract.LastName, contract.Email),
                string.IsNullOrWhiteSpace(contract.Model)
                    ? $"#{contract.CisloBicykla}"
                    : $"{contract.Model} · #{contract.CisloBicykla}",
                DateOnly.FromDateTime(contract.SigningDate.AddYears(1))))
            .Where(contract => contract.ExpirationDate >= today)
            .OrderBy(contract => contract.ExpirationDate)
            .Take(5)
            .ToList();
    }

    private static string FormatTenantName(string firstName, string lastName, string? email)
    {
        var fullName = $"{firstName} {lastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? email ?? "—" : fullName;
    }

    private async Task<IReadOnlyList<PrototypeActivity>> GetActivitiesAsync(int? perSourceLimit,
        CancellationToken cancellationToken)
    {
        IQueryable<Zmluva> rentalsQuery = db.Zmluvy.AsNoTracking()
            .Where(contract => contract.DatumVytvorenia.HasValue)
            .OrderByDescending(contract => contract.DatumVytvorenia);
        if (perSourceLimit.HasValue)
            rentalsQuery = rentalsQuery.Take(perSourceLimit.Value);
        var rentals = await rentalsQuery
            .Select(contract => new
            {
                contract.Id,
                contract.CisloZmluvy,
                Timestamp = contract.DatumVytvorenia!.Value,
                contract.Prenajom.User.Meno,
                contract.Prenajom.User.Priezvisko,
                contract.Prenajom.User.Email,
                contract.Prenajom.Bicykel.Model,
                contract.Prenajom.Bicykel.CisloBicykla
            })
            .ToListAsync(cancellationToken);

        IQueryable<Zmluva> contractsQuery = db.Zmluvy.AsNoTracking()
            .Where(contract => contract.DatumPodpisu.HasValue)
            .OrderByDescending(contract => contract.DatumPodpisu);
        if (perSourceLimit.HasValue)
            contractsQuery = contractsQuery.Take(perSourceLimit.Value);
        var contracts = await contractsQuery
            .Select(contract => new
            {
                contract.Id,
                contract.CisloZmluvy,
                Timestamp = contract.DatumPodpisu!.Value,
                contract.Prenajom.User.Meno,
                contract.Prenajom.User.Priezvisko,
                contract.Prenajom.User.Email
            })
            .ToListAsync(cancellationToken);

        IQueryable<Platba> paymentsQuery = db.Platby.AsNoTracking()
            .Where(payment => payment.DatumPlatby.HasValue)
            .OrderByDescending(payment => payment.DatumPlatby);
        if (perSourceLimit.HasValue)
            paymentsQuery = paymentsQuery.Take(perSourceLimit.Value);
        var payments = await paymentsQuery
            .Select(payment => new
            {
                payment.Id,
                payment.Suma,
                ContractNumber = payment.Prenajom.Zmluva == null
                    ? null
                    : payment.Prenajom.Zmluva.CisloZmluvy,
                Timestamp = payment.DatumPlatby!.Value,
                payment.Prenajom.User.Meno,
                payment.Prenajom.User.Priezvisko,
                payment.Prenajom.User.Email
            })
            .ToListAsync(cancellationToken);

        IQueryable<Bicykel> bikesQuery = db.Bicykle.AsNoTracking()
            .OrderByDescending(bike => bike.DatumPridania);
        if (perSourceLimit.HasValue)
            bikesQuery = bikesQuery.Take(perSourceLimit.Value);
        var bikes = await bikesQuery
            .Select(bike => new
            {
                bike.Model,
                bike.CisloBicykla,
                Timestamp = bike.DatumPridania
            })
            .ToListAsync(cancellationToken);

        IQueryable<Hodnotenie> feedbackQuery = db.Hodnotenia.AsNoTracking()
            .OrderByDescending(feedback => feedback.DatumOdoslania);
        if (perSourceLimit.HasValue)
            feedbackQuery = feedbackQuery.Take(perSourceLimit.Value);
        var feedback = await feedbackQuery
            .Select(item => new
            {
                item.Tema,
                item.Rating,
                item.Komentar,
                Timestamp = item.DatumOdoslania,
                item.Pouzivatel.Meno,
                item.Pouzivatel.Priezvisko,
                item.Pouzivatel.Email
            })
            .ToListAsync(cancellationToken);

        IQueryable<Servis> servicesQuery = db.Servisy.AsNoTracking()
            .Where(service => service.DatumServisu.HasValue)
            .OrderByDescending(service => service.DatumServisu);
        if (perSourceLimit.HasValue)
            servicesQuery = servicesQuery.Take(perSourceLimit.Value);
        var services = await servicesQuery
            .Select(service => new
            {
                service.Id,
                service.Popis,
                service.Stav,
                service.Bicykel.Model,
                service.Bicykel.CisloBicykla,
                Timestamp = service.DatumServisu!.Value,
                FirstName = service.User == null ? null : service.User.Meno,
                LastName = service.User == null ? null : service.User.Priezvisko,
                Email = service.User == null ? null : service.User.Email
            })
            .ToListAsync(cancellationToken);

        IQueryable<SpravaKonverzacie> messagesQuery = db.SpravyKonverzacie.AsNoTracking()
            .OrderByDescending(message => message.DatumOdoslania);
        if (perSourceLimit.HasValue)
            messagesQuery = messagesQuery.Take(perSourceLimit.Value);
        var messages = await messagesQuery
            .Select(message => new
            {
                message.Konverzacia.Nazov,
                message.Text,
                Timestamp = message.DatumOdoslania,
                message.Odosielatel.Meno,
                message.Odosielatel.Priezvisko,
                message.Odosielatel.Email
            })
            .ToListAsync(cancellationToken);

        var activities = new List<PrototypeActivity>(rentals.Count + contracts.Count + payments.Count +
            bikes.Count + feedback.Count + services.Count + messages.Count);
        activities.AddRange(rentals.Select(rental =>
        {
            var tenant = FormatTenantName(rental.Meno, rental.Priezvisko, rental.Email);
            var bicycle = string.IsNullOrWhiteSpace(rental.Model)
                ? $"BK-{rental.CisloBicykla:D3}"
                : $"{rental.Model} · BK-{rental.CisloBicykla:D3}";
            var contractNumber = string.IsNullOrWhiteSpace(rental.CisloZmluvy)
                ? $"Zmluva #{rental.Id}"
                : rental.CisloZmluvy;

            return new PrototypeActivity(
                "bike",
                "Vytvorený prenájom",
                $"{tenant} · {bicycle} · {contractNumber}",
                rental.Timestamp,
                FormatRelativeTime(rental.Timestamp));
        }));
        activities.AddRange(contracts.Select(contract => new PrototypeActivity(
            "file",
            "Uzavretá zmluva",
            $"{FormatTenantName(contract.Meno, contract.Priezvisko, contract.Email)} · " +
            (string.IsNullOrWhiteSpace(contract.CisloZmluvy)
                ? $"Zmluva #{contract.Id}"
                : contract.CisloZmluvy),
            contract.Timestamp,
            FormatRelativeTime(contract.Timestamp))));
        activities.AddRange(payments.Select(payment => new PrototypeActivity(
            "card",
            "Prijatá platba",
            $"{FormatTenantName(payment.Meno, payment.Priezvisko, payment.Email)} · " +
            $"{PrototypeOperations.Money(payment.Suma)} · " +
            (string.IsNullOrWhiteSpace(payment.ContractNumber)
                ? $"Platba #{payment.Id}"
                : payment.ContractNumber),
            payment.Timestamp,
            FormatRelativeTime(payment.Timestamp))));
        activities.AddRange(bikes.Select(bike => new PrototypeActivity(
            "bike",
            "Pridaný bicykel",
            string.IsNullOrWhiteSpace(bike.Model)
                ? $"BK-{bike.CisloBicykla:D3}"
                : $"{bike.Model} · BK-{bike.CisloBicykla:D3}",
            bike.Timestamp,
            FormatRelativeTime(bike.Timestamp))));
        activities.AddRange(feedback.Select(item => new PrototypeActivity(
            "info",
            "Odoslaná spätná väzba",
            $"{FormatTenantName(item.Meno, item.Priezvisko, item.Email)} · {T(item.Tema)} · " +
            $"{item.Rating}/5 · {PreviewActivityText(item.Komentar)}",
            item.Timestamp,
            FormatRelativeTime(item.Timestamp))));
        activities.AddRange(services.Select(service =>
        {
            var bicycle = string.IsNullOrWhiteSpace(service.Model)
                ? $"Bicykel #{service.CisloBicykla}"
                : $"{service.Model} · #{service.CisloBicykla}";
            var serviceUser = FormatTenantName(service.FirstName ?? "", service.LastName ?? "", service.Email);
            var detail = $"{bicycle} · {serviceUser}";
            if (!string.IsNullOrWhiteSpace(service.Popis))
                detail += $" · {service.Popis}";
            if (!string.IsNullOrWhiteSpace(service.Stav))
                detail += $" · {T(service.Stav)}";

            return new PrototypeActivity(
                "wrench",
                "Servisný úkon",
                detail,
                service.Timestamp,
                FormatRelativeTime(service.Timestamp));
        }));
        activities.AddRange(messages.Select(message => new PrototypeActivity(
            "mail",
            "Odoslaná správa",
            $"{message.Nazov} · {FormatTenantName(message.Meno, message.Priezvisko, message.Email)} · " +
            PreviewActivityText(message.Text),
            message.Timestamp,
            FormatRelativeTime(message.Timestamp))));

        var orderedActivities = activities.OrderByDescending(activity => activity.Timestamp);
        return perSourceLimit.HasValue
            ? orderedActivities.Take(perSourceLimit.Value).ToList()
            : orderedActivities.ToList();
    }

    private static string FormatRelativeTime(DateTime timestamp)
    {
        var difference = DateTime.Now - timestamp;
        if (difference < TimeSpan.Zero)
        {
            var until = -difference;
            if (until.TotalMinutes < 1)
                return T("o chvíľu");
            if (until.TotalHours < 1)
                return T("o {0} min", (int)Math.Ceiling(until.TotalMinutes));
            if (until.TotalDays < 1)
            {
                var hours = (int)Math.Ceiling(until.TotalHours);
                return hours == 1 ? T("o 1 hodinu") : T("o {0} hodín", hours);
            }

            var futureDays = (int)Math.Ceiling(until.TotalDays);
            return futureDays switch
            {
                1 => T("o 1 deň"),
                >= 2 and <= 4 => T("o {0} dni", futureDays),
                _ => T("o {0} dní", futureDays)
            };
        }

        if (difference.TotalMinutes < 1)
            return T("práve teraz");
        if (difference.TotalHours < 1)
            return T("pred {0} min", (int)difference.TotalMinutes);
        if (difference.TotalDays < 1)
        {
            var hours = (int)difference.TotalHours;
            return hours == 1 ? T("pred 1 hodinou") : T("pred {0} hodinami", hours);
        }

        var days = (int)difference.TotalDays;
        return days == 1 ? T("pred 1 dňom") : T("pred {0} dňami", days);
    }

    private static string PreviewActivityText(string text)
    {
        const int maxLength = 120;
        var preview = text.Trim();
        return preview.Length <= maxLength ? preview : $"{preview[..maxLength]}…";
    }
}

public record UpcomingContractViewModel(string ContractNumber, string Tenant, string Bicycle, DateOnly ExpirationDate);
