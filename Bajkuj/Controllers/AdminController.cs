using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Controllers;

[Authorize(Roles = RoleSeeder.Roles.Admin)]
public class AdminController(ApplicationDbContext db) : Controller
{
    [HttpGet("/admin/{section}", Name = "Admin")]
    public async Task<IActionResult> Preview(string section, CancellationToken cancellationToken)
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
            return View("~/Views/Shared/_PrototypeBicykle.cshtml", bikes);
        }

        if (section == "index")
        {
            ViewData["TotalBikes"] = await db.Bicykle.CountAsync(cancellationToken);
            ViewData["AvailableBikes"] = await db.Bicykle
                .CountAsync(bike => bike.Stav == "VOLNI", cancellationToken);
            ViewData["RentedBikes"] = await db.Prenajmy
                .Where(rental => rental.Stav == "PRENAJATY")
                .Select(rental => rental.BicykelId)
                .Distinct()
                .CountAsync(cancellationToken);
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

        return View($"~/Views/Admin/{section}.cshtml");
    }

    private async Task<IReadOnlyList<PrototypeActivity>> GetActivitiesAsync(int? perSourceLimit,
        CancellationToken cancellationToken)
    {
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
                Timestamp = contract.DatumPodpisu!.Value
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
                Timestamp = payment.DatumPlatby!.Value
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
                Timestamp = service.DatumServisu!.Value
            })
            .ToListAsync(cancellationToken);

        var activities = new List<PrototypeActivity>(contracts.Count + payments.Count + services.Count);
        activities.AddRange(contracts.Select(contract => new PrototypeActivity(
            "file",
            "Uzavretá zmluva",
            string.IsNullOrWhiteSpace(contract.CisloZmluvy)
                ? $"Zmluva #{contract.Id}"
                : contract.CisloZmluvy,
            contract.Timestamp,
            FormatRelativeTime(contract.Timestamp))));
        activities.AddRange(payments.Select(payment => new PrototypeActivity(
            "card",
            "Prijatá platba",
            $"{PrototypeOperations.Money(payment.Suma)} · " +
            (string.IsNullOrWhiteSpace(payment.ContractNumber)
                ? $"Platba #{payment.Id}"
                : payment.ContractNumber),
            payment.Timestamp,
            FormatRelativeTime(payment.Timestamp))));
        activities.AddRange(services.Select(service =>
        {
            var bicycle = string.IsNullOrWhiteSpace(service.Model)
                ? $"Bicykel #{service.CisloBicykla}"
                : $"{service.Model} · #{service.CisloBicykla}";
            var detail = string.IsNullOrWhiteSpace(service.Popis)
                ? bicycle
                : $"{bicycle} · {service.Popis}";
            if (!string.IsNullOrWhiteSpace(service.Stav))
                detail += $" · {service.Stav}";

            return new PrototypeActivity(
                "wrench",
                "Servisný úkon",
                detail,
                service.Timestamp,
                FormatRelativeTime(service.Timestamp));
        }));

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
                return "o chvíľu";
            if (until.TotalHours < 1)
                return $"o {(int)Math.Ceiling(until.TotalMinutes)} min";
            if (until.TotalDays < 1)
            {
                var hours = (int)Math.Ceiling(until.TotalHours);
                return hours == 1 ? "o 1 hodinu" : $"o {hours} hodín";
            }

            var futureDays = (int)Math.Ceiling(until.TotalDays);
            return futureDays switch
            {
                1 => "o 1 deň",
                >= 2 and <= 4 => $"o {futureDays} dni",
                _ => $"o {futureDays} dní"
            };
        }

        if (difference.TotalMinutes < 1)
            return "práve teraz";
        if (difference.TotalHours < 1)
            return $"pred {(int)difference.TotalMinutes} min";
        if (difference.TotalDays < 1)
        {
            var hours = (int)difference.TotalHours;
            return hours == 1 ? "pred 1 hodinou" : $"pred {hours} hodinami";
        }

        var days = (int)difference.TotalDays;
        return days == 1 ? "pred 1 dňom" : $"pred {days} dňami";
    }
}
