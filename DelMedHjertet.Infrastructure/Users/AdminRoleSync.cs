using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace DelMedHjertet.Infrastructure.Users;

// Kører ved opstart (AD17). Får listen med konto-id'er givet ind af Program.cs og ved ikke, hvor den kommer fra (AD18).
// Q1: listen indeholder kontoens id (IdentityUserId) og ikke e-mailen. E-mails bekræftes ikke i appen, så den, der
// oprettede en konto med en e-mail fra listen, ville blive admin. Et id er tilfældigt og kan ikke genskabes af en anden,
// heller ikke hvis den rigtige konto slettes.
public class AdminRoleSync(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    ILogger<AdminRoleSync> logger)
{
    public async Task SyncAsync(IEnumerable<string>? configuredUserIds)
    {
        // Rollen oprettes første gang, så ejeren ikke skal gøre noget i databasen.
        if (!await roles.RoleExistsAsync(Roles.Admin))
            Ensure(await roles.CreateAsync(new IdentityRole(Roles.Admin)));

        // Kun konti, der findes, kan få rollen.
        var wanted = new List<string>();
        var unknown = 0;
        foreach (var id in (configuredUserIds ?? []).Where(id => !string.IsNullOrWhiteSpace(id))
                     .Select(id => id.Trim()).Distinct())
        {
            if (await users.FindByIdAsync(id) is { } account)
                wanted.Add(account.Id);
            else
                unknown++;
        }

        // Q4: en advarsel, så ejeren opdager et forkert eller forældet id på listen.
        if (unknown > 0)
            logger.LogWarning("{Unknown} id'er på admin-listen har ingen konto. Tjek Admin:UserIds.", unknown);

        var current = await users.GetUsersInRoleAsync(Roles.Admin);
        var plan = AdminRolePlan.Create(current.Select(account => account.Id), wanted);

        foreach (var id in plan.ToAdd)
            Ensure(await users.AddToRoleAsync((await users.FindByIdAsync(id))!, Roles.Admin));

        foreach (var id in plan.ToRemove)
        {
            var account = current.First(admin => admin.Id == id);
            Ensure(await users.RemoveFromRoleAsync(account, Roles.Admin));
            // Nyt sikkerhedsstempel, så den tidligere admins cookie med rollen er ugyldig senest om 5 minutter.
            Ensure(await users.UpdateSecurityStampAsync(account));
        }

        // Kun antal og id'er, ingen e-mails i loggen (A09).
        logger.LogInformation("Admin-roller synkroniseret: {Added} tilføjet {AddedIds}, {Removed} fjernet {RemovedIds}.",
            plan.ToAdd.Count, plan.ToAdd, plan.ToRemove.Count, plan.ToRemove);
    }

    // En rolle, der ikke kan gives eller fjernes, må ikke ignoreres i stilhed. Appen starter ikke.
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Admin-rollen kunne ikke synkroniseres: "
                + string.Join(", ", result.Errors.Select(error => error.Code)));
    }
}
