using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Database;

public sealed class UserProfiles(DelMedHjertetDbContext db) : IUserProfiles
{
    public async Task<int?> FindProfileIdAsync(string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var id = await db.UserProfiles.AsNoTracking()
            .Where(user => user.IdentityUserId == identityUserId)
            .Select(user => (int?)user.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return id;
    }
}
