using DelMedHjertet.Application.Users;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Users;

// Profil (navn), Identity-konto (e-mail), antal opslag og admin-rolle i én forespørgsel (AD8).
// Kun de fem felter i AdminUserSummary læses. Hash og sikkerhedsstempel hentes aldrig.
public class AdminUserQueries(DelMedHjertetDbContext db) : IAdminUserQueries
{
    private static readonly string AdminRoleName = Roles.Admin.ToUpperInvariant(); // Identitys NormalizedName

    public async Task<IReadOnlyList<AdminUserSummary>> GetUserPageAsync(int skip, int take,
        CancellationToken cancellationToken = default) =>
        await db.UserProfiles
            .AsNoTracking()
            .Join(db.Users, profile => profile.IdentityUserId, account => account.Id,
                (profile, account) => new { profile, account })
            // Sorteres før projektionen, fordi EF ikke kan sortere på felterne i en record.
            .OrderBy(row => row.profile.Name)
            .ThenBy(row => row.profile.Id)
            .Skip(skip)
            .Take(take)
            .Select(row => new AdminUserSummary(
                row.profile.Id,
                row.profile.Name,
                row.account.Email ?? "",
                db.Listings.Count(listing => listing.OwnerId == row.profile.Id),
                db.UserRoles.Any(userRole => userRole.UserId == row.account.Id
                    && db.Roles.Any(role => role.Id == userRole.RoleId && role.NormalizedName == AdminRoleName))))
            .ToListAsync(cancellationToken);
}
