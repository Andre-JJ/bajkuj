using Bajkuj.Data;
using Bajkuj.Data.Seed;
using Bajkuj.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.ViewComponents;

public sealed class UserMessageNotificationsViewComponent(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken = default)
    {
        var userId = users.GetUserId(HttpContext.User);
        var messages = new List<SpravaKonverzacie>();
        if (userId is not null)
        {
            var adminRoleIds = await db.Roles.AsNoTracking()
                .Where(role => role.Name == RoleSeeder.Roles.Admin)
                .Select(role => role.Id)
                .ToListAsync(cancellationToken);

            if (adminRoleIds.Count > 0)
            {
                messages = await db.SpravyKonverzacie.AsNoTracking()
                    .Where(message => message.Konverzacia.UserId == userId &&
                                      message.OdosielatelId != userId &&
                                      db.UserRoles.Any(userRole =>
                                          userRole.UserId == message.OdosielatelId &&
                                          adminRoleIds.Contains(userRole.RoleId)))
                    .Include(message => message.Konverzacia)
                    .Include(message => message.Odosielatel)
                    .OrderByDescending(message => message.DatumOdoslania)
                    .ThenByDescending(message => message.Id)
                    .Take(5)
                    .ToListAsync(cancellationToken);
            }
        }

        return View("~/Views/Shared/_PrototypeNotifications.cshtml", messages);
    }
}
