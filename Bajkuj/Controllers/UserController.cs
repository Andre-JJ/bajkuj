using Bajkuj.Data;
using Bajkuj.Models;
using Bajkuj.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static Bajkuj.Localization.AppText;

namespace Bajkuj.Controllers;

[Authorize]
public class UserController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    ContractDraftService contractDrafts) : Controller
{
    private static readonly HashSet<string> FeedbackTopics =
    [
        "Prevzatie bicykla",
        "Vrátenie bicykla",
        "Servis",
        "Komunikácia"
    ];

    [HttpGet("/user/{section}", Name = "User")]
    public async Task<IActionResult> Preview(string section, int? conversationId,
        CancellationToken cancellationToken)
    {
        if (!PrototypeNavigation.User.Any(item => item.Section == section))
            return NotFound();

        ViewData["PrototypeRole"] = "user";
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

        if (section == "zmluvy")
        {
            var userId = users.GetUserId(User);
            if (userId is null)
                return Forbid();

            var contracts = await db.Zmluvy.AsNoTracking()
                .Where(contract => contract.Prenajom.UserId == userId)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.User)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.Bicykel)
                .Include(contract => contract.Prenajom).ThenInclude(rental => rental.Platby)
                .OrderByDescending(contract => contract.Prenajom.DatumOd)
                .ToListAsync(cancellationToken);
            return View("~/Views/User/zmluvy.cshtml", contracts);
        }

        if (section == "platby")
        {
            var userId = users.GetUserId(User);
            if (userId is null)
                return Forbid();

            var payments = await db.Platby.AsNoTracking()
                .Where(payment => payment.Prenajom.UserId == userId)
                .Include(payment => payment.Prenajom).ThenInclude(rental => rental.Zmluva)
                .Include(payment => payment.Prenajom).ThenInclude(rental => rental.Bicykel)
                .ToListAsync(cancellationToken);
            return View("~/Views/User/platby.cshtml", payments);
        }

        if (section == "servis")
        {
            var userId = users.GetUserId(User);
            if (userId is null)
                return Forbid();

            var services = await db.Servisy.AsNoTracking()
                .Where(service => service.UserId == userId ||
                    (service.UserId == null && db.Prenajmy.Any(rental =>
                        rental.UserId == userId && rental.BicykelId == service.BicykelId)))
                .Include(service => service.Bicykel)
                .OrderByDescending(service => service.Id)
                .ToListAsync(cancellationToken);

            ViewData["ServiceRequestSuccess"] = TempData["ServiceRequestSuccess"];
            return View("~/Views/User/servis.cshtml", services);
        }

        if (section == "komunikacia")
        {
            var userId = users.GetUserId(User);
            if (userId is null)
                return Forbid();

            var conversations = await db.Konverzacie.AsNoTracking()
                .Where(conversation => conversation.UserId == userId)
                .Include(conversation => conversation.Pouzivatel)
                .Include(conversation => conversation.Spravy).ThenInclude(message => message.Odosielatel)
                .ToListAsync(cancellationToken);

            ViewData["SelectedConversationId"] = conversationId;
            ViewData["CommunicationSuccess"] = TempData["CommunicationSuccess"];
            ViewData["CommunicationError"] = TempData["CommunicationError"];
            return View("~/Views/User/komunikacia.cshtml", OrderConversations(conversations));
        }

        if (section == "spatna-vazba")
        {
            var userId = users.GetUserId(User);
            if (userId is null)
                return Forbid();

            ViewData["MyFeedback"] = await GetUserFeedbackAsync(userId, cancellationToken);
            ViewData["FeedbackSuccess"] = TempData["FeedbackSuccess"];
            return View("~/Views/User/spatna-vazba.cshtml", new SubmitFeedbackViewModel());
        }

        if (section == "index")
        {
            var userId = users.GetUserId(User);
            var today = DateTime.Today;
            ViewData["ActiveRentals"] = await db.Prenajmy.CountAsync(rental =>
                rental.UserId == userId && rental.DatumOd <= today &&
                (rental.DatumDo == null || rental.DatumDo > today), cancellationToken);
        }

        return View($"~/Views/User/{section}.cshtml");
    }

    [HttpPost("/user/spatna-vazba", Name = "SubmitUserFeedback")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitFeedback(SubmitFeedbackViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "spatna-vazba";

        if (model.Tema is null || !FeedbackTopics.Contains(model.Tema))
            ModelState.AddModelError(nameof(model.Tema), T("Vyberte platnú tému."));

        if (!int.TryParse(model.Rating, out var rating) || rating is < 1 or > 5)
            ModelState.AddModelError(nameof(model.Rating), T("Vyberte hodnotenie od 1 do 5."));

        if (string.IsNullOrWhiteSpace(model.Komentar))
            ModelState.AddModelError(nameof(model.Komentar), T("Zadajte komentár."));
        else if (model.Komentar.Trim().Length > 500)
            ModelState.AddModelError(nameof(model.Komentar), T("Komentár môže mať najviac 500 znakov."));

        if (!ModelState.IsValid)
        {
            ViewData["MyFeedback"] = await GetUserFeedbackAsync(userId, cancellationToken);
            return View("~/Views/User/spatna-vazba.cshtml", model);
        }

        db.Hodnotenia.Add(new Hodnotenie
        {
            UserId = userId,
            Tema = model.Tema!,
            Rating = rating,
            Komentar = model.Komentar!.Trim(),
            DatumOdoslania = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        TempData["FeedbackSuccess"] = T("Hodnotenie bolo uložené.");
        return RedirectToRoute("User", new { section = "spatna-vazba" });
    }

    private Task<List<Hodnotenie>> GetUserFeedbackAsync(string userId, CancellationToken cancellationToken) =>
        db.Hodnotenia.AsNoTracking()
            .Where(feedback => feedback.UserId == userId)
            .OrderByDescending(feedback => feedback.DatumOdoslania)
            .ThenByDescending(feedback => feedback.Id)
            .ToListAsync(cancellationToken);

    [HttpGet("/user/komunikacia/nova", Name = "UserNewConversation")]
    public IActionResult NewConversation()
    {
        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "komunikacia";
        return View("~/Views/User/komunikacia-nova.cshtml", new NewConversationViewModel());
    }

    [HttpPost("/user/komunikacia/nova", Name = "SubmitUserConversation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitNewConversation(NewConversationViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "komunikacia";
        ValidateConversationInput(model, ModelState);
        if (!ModelState.IsValid)
            return View("~/Views/User/komunikacia-nova.cshtml", model);

        var now = DateTime.UtcNow;
        var conversation = new Konverzacia
        {
            Nazov = model.Nazov!.Trim(),
            UserId = userId,
            DatumVytvorenia = now,
            Spravy =
            [
                new SpravaKonverzacie
                {
                    OdosielatelId = userId,
                    Text = model.Text!.Trim(),
                    DatumOdoslania = now
                }
            ]
        };

        db.Konverzacie.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);

        TempData["CommunicationSuccess"] = T("Konverzácia bola vytvorená.");
        return RedirectToRoute("User", new { section = "komunikacia", conversationId = conversation.Id });
    }

    [HttpPost("/user/komunikacia/{id:int}/odpoved", Name = "UserReplyToConversation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReplyToConversation(int id, ReplyToConversationViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        var conversation = await db.Konverzacie
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);
        if (conversation is null)
            return NotFound();

        if (!ValidateMessageInput(model.Text, ModelState))
        {
            TempData["CommunicationError"] = T(ModelState[nameof(model.Text)]!.Errors[0].ErrorMessage);
            return RedirectToRoute("User", new { section = "komunikacia", conversationId = id });
        }

        db.SpravyKonverzacie.Add(new SpravaKonverzacie
        {
            KonverzaciaId = conversation.Id,
            OdosielatelId = userId,
            Text = model.Text!.Trim(),
            DatumOdoslania = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        TempData["CommunicationSuccess"] = T("Odpoveď bola odoslaná.");
        return RedirectToRoute("User", new { section = "komunikacia", conversationId = conversation.Id });
    }

    private static List<Konverzacia> OrderConversations(List<Konverzacia> conversations) =>
        conversations
            .OrderByDescending(conversation => conversation.Spravy
                .Select(message => message.DatumOdoslania)
                .DefaultIfEmpty(conversation.DatumVytvorenia)
                .Max())
            .ThenByDescending(conversation => conversation.Id)
            .ToList();

    private static void ValidateConversationInput(NewConversationViewModel model,
        Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState)
    {
        if (string.IsNullOrWhiteSpace(model.Nazov))
            modelState.AddModelError(nameof(model.Nazov), T("Zadajte názov konverzácie."));
        else if (model.Nazov.Trim().Length > 160)
            modelState.AddModelError(nameof(model.Nazov), T("Názov konverzácie môže mať najviac 160 znakov."));

        ValidateMessageInput(model.Text, modelState);
    }

    private static bool ValidateMessageInput(string? text,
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

    [HttpGet("/user/servis/ziadost", Name = "UserServiceRequest")]
    public async Task<IActionResult> ServiceRequest(CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "servis";
        ViewData["EligibleServiceBikes"] = await GetEligibleServiceBikesAsync(userId, cancellationToken);
        return View("~/Views/User/servis-ziadost.cshtml", new ServiceRequestViewModel());
    }

    [HttpPost("/user/servis/ziadost", Name = "SubmitUserServiceRequest")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitServiceRequest(ServiceRequestViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        var eligibleBikes = await GetEligibleServiceBikesAsync(userId, cancellationToken);
        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "servis";
        ViewData["EligibleServiceBikes"] = eligibleBikes;

        if (model.BicykelId is null)
            ModelState.AddModelError(nameof(model.BicykelId), T("Vyberte bicykel."));
        else if (eligibleBikes.All(bike => bike.Id != model.BicykelId.Value))
            return Forbid();

        if (string.IsNullOrWhiteSpace(model.Popis))
            ModelState.AddModelError(nameof(model.Popis), T("Popíšte dôvod požiadavky na servis."));

        if (!ModelState.IsValid)
            return View("~/Views/User/servis-ziadost.cshtml", model);

        var service = new Servis
        {
            BicykelId = model.BicykelId!.Value,
            UserId = userId,
            Popis = model.Popis!.Trim(),
            Stav = "Čaká na schválenie"
        };
        db.Servisy.Add(service);
        await db.SaveChangesAsync(cancellationToken);

        TempData["ServiceRequestSuccess"] = T("Žiadosť o servis bola odoslaná na schválenie.");
        return RedirectToRoute("User", new { section = "servis" });
    }

    private Task<List<Bicykel>> GetEligibleServiceBikesAsync(string userId, CancellationToken cancellationToken) =>
        db.Bicykle.AsNoTracking()
            .Where(bike => db.Prenajmy.Any(rental =>
                rental.UserId == userId && rental.BicykelId == bike.Id))
            .OrderBy(bike => bike.CisloBicykla)
            .ToListAsync(cancellationToken);

    [HttpGet("/bicykle/{id:int}/prenajat", Name = "rent-bike")]
    public Task<IActionResult> Rent(int id, DateTime? startDate, CancellationToken cancellationToken) =>
        ShowRentalPreview(id, startDate, "prenajat", cancellationToken);

    [HttpGet("/prenajat", Name = "start-rental")]
    public IActionResult StartRental(int bikeId) => RedirectToRoute("rent-bike", new { id = bikeId });

    [HttpGet("/bicykle/{id:int}/platba", Name = "rental-payment")]
    public Task<IActionResult> Checkout(int id, DateTime? startDate, CancellationToken cancellationToken) =>
        ShowRentalPreview(id, startDate, "platba", cancellationToken);

    [HttpGet("/moje-prenajmy", Name = "my-rentals")]
    public async Task<IActionResult> MyRentals(CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        var rentals = await db.Prenajmy.AsNoTracking()
            .Where(rental => rental.UserId == userId)
            .Include(rental => rental.Bicykel)
            .Include(rental => rental.Zmluva)
            .OrderByDescending(rental => rental.DatumOd)
            .ToListAsync(cancellationToken);

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        ViewData["RentalRequestSuccess"] = TempData["RentalRequestSuccess"];
        return View("~/Views/User/moje-prenajmy.cshtml", rentals);
    }

    [HttpGet("/user/zmluvy/{id:int}/dokument", Name = "UserContractDocument")]
    public async Task<IActionResult> DownloadContractDocument(int id, CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        var contract = await db.Zmluvy.AsNoTracking()
            .Where(item => item.Id == id && item.Prenajom.UserId == userId)
            .Include(item => item.Prenajom).ThenInclude(rental => rental.User)
            .Include(item => item.Prenajom).ThenInclude(rental => rental.Bicykel)
            .SingleOrDefaultAsync(cancellationToken);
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

    [HttpPost("/bicykle/{id:int}/checkout", Name = "submit-rental-checkout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRentalCheckout(int id, RentalCheckoutViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Forbid();

        if (model.BicykelId <= 0 || model.BicykelId != id)
            return BadRequest();

        if (ModelState[nameof(model.DatumOd)]?.Errors.Count > 0)
        {
            ModelState.Remove(nameof(model.DatumOd));
            model.DatumOd = DateTime.Today;
            ModelState.AddModelError(nameof(model.DatumOd), T("Vyberte platný dátum začiatku prenájmu."));
            return await ReturnCheckoutWithErrorsAsync(id, model, cancellationToken);
        }

        var start = model.DatumOd.Date;
        if (!ModelState.IsValid)
            return await ReturnCheckoutWithErrorsAsync(id, model, cancellationToken);

        if (start < DateTime.Today || start.Year >= 9998)
        {
            ModelState.AddModelError(nameof(model.DatumOd), T("Vyberte platný dátum začiatku prenájmu."));
            return await ReturnCheckoutWithErrorsAsync(id, model, cancellationToken);
        }

        var end = start.AddYears(1);
        string? storedDocumentKey = null;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,
            cancellationToken);

        try
        {
            // Every checkout locks the same bicycle row before checking its schedule.
            var lockedBicycles = await db.Bicykle
                .FromSqlInterpolated($"SELECT * FROM `Bicykle` WHERE `Id` = {id} FOR UPDATE")
                .ToListAsync(cancellationToken);
            var bicycle = lockedBicycles.SingleOrDefault();
            if (bicycle is null)
                return NotFound();

            if (start < DateTime.Today)
            {
                await transaction.RollbackAsync(cancellationToken);
                ModelState.AddModelError(nameof(model.DatumOd), T("Vyberte platný dátum začiatku prenájmu."));
                return await ReturnCheckoutWithErrorsAsync(id, model, cancellationToken);
            }

            var existingRental = await db.Prenajmy.AnyAsync(rental =>
                rental.UserId == userId && rental.BicykelId == id &&
                rental.DatumOd == start && rental.DatumDo == end &&
                rental.Stav != RentalAvailabilityRules.RejectedStatus, cancellationToken);
            if (existingRental)
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["RentalRequestSuccess"] = T("Tento prenájom už máte zaevidovaný.");
                return RedirectToRoute("my-rentals");
            }

            if (!RentalAvailabilityRules.IsEligible(bicycle))
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["RentalNotice"] = T("Tento bicykel už nie je dostupný.");
                return RedirectToRoute("prototype-user", new { section = "bicykle" });
            }

            var utcNow = DateTime.UtcNow;
            var blockingRentals = RentalAvailabilityRules.BlockingRentals(db, start, end, utcNow);
            if (await blockingRentals.AnyAsync(rental => rental.BicykelId == id, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                ModelState.AddModelError(nameof(model.DatumOd), T("Vybraný termín už nie je dostupný."));
                return await ReturnCheckoutWithErrorsAsync(id, model, cancellationToken);
            }

            var user = await db.Users.SingleAsync(item => item.Id == userId, cancellationToken);
            var rental = new Prenajom
            {
                UserId = userId,
                User = user,
                BicykelId = bicycle.Id,
                Bicykel = bicycle,
                DatumOd = start,
                DatumDo = end,
                CelkovaCena = bicycle.CenaRocne,
                Stav = "CAKA"
            };
            rental.Platby.Add(new Platba
            {
                Suma = bicycle.CenaRocne,
                DatumPlatby = null,
                SposobPlatby = null,
                Stav = "Čaká na úhradu"
            });
            var contract = new Zmluva
            {
                Prenajom = rental,
                DatumVytvorenia = utcNow,
                DatumPodpisu = null,
                Stav = "Čaká na schválenie"
            };
            rental.Zmluva = contract;

            db.Prenajmy.Add(rental);
            await db.SaveChangesAsync(cancellationToken);

            contract.CisloZmluvy = $"ZML-{utcNow.Year}-{contract.Id}";
            await db.SaveChangesAsync(cancellationToken);

            storedDocumentKey = await contractDrafts.GenerateAndStoreAsync(contract, cancellationToken);
            contract.DokumentUrl = storedDocumentKey;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            TempData["RentalRequestSuccess"] = T("Prenájom čaká na ďalší postup. Platba nebola vykonaná.");
            return RedirectToRoute("my-rentals");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            contractDrafts.TryDelete(storedDocumentKey);
            throw;
        }
    }

    private async Task<IActionResult> ShowRentalPreview(int id, DateTime? startDate, string view,
        CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var start = startDate?.Date ?? today;
        if (!ModelState.IsValid || start < today || start.Year >= 9998)
            return BadRequest();

        var bike = await db.Bicykle.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (bike is null)
            return NotFound();

        var end = start.AddYears(1);
        var available = RentalAvailabilityRules.IsEligible(bike) &&
            !await RentalAvailabilityRules.BlockingRentals(db, start, end, DateTime.UtcNow)
                .AnyAsync(rental => rental.BicykelId == id, cancellationToken);

        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        ViewData["RentalBicycle"] = bike;
        ViewData["RentalAvailable"] = available;
        ViewData["RentalNotice"] = TempData["RentalNotice"] ??
            (available ? null : T("Vybraný termín už nie je dostupný."));
        return View($"~/Views/User/{view}.cshtml", new RentalCheckoutViewModel
        {
            BicykelId = bike.Id,
            DatumOd = start
        });
    }

    private async Task<IActionResult> ReturnCheckoutWithErrorsAsync(int id, RentalCheckoutViewModel model,
        CancellationToken cancellationToken)
    {
        var bicycle = await db.Bicykle.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id,
            cancellationToken);
        if (bicycle is null)
            return NotFound();

        model.BicykelId = bicycle.Id;
        ViewData["RentalBicycle"] = bicycle;
        ViewData["PrototypeRole"] = "user";
        ViewData["PrototypeSection"] = "bicykle";
        ViewData["RentalAvailable"] = false;
        return View("~/Views/User/platba.cshtml", model);
    }
}
