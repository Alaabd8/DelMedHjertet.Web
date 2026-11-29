using DelMedHjertet.Application.Users;
using Microsoft.AspNetCore.Identity;

namespace DelMedHjertet.Infrastructure.Users;

// Spørger databasen hver gang og stoler ikke på claims i cookie eller token, så en fjernet rolle virker med det
// samme (AD5, Dependency Inversion).
public class IdentityUserRoles(UserManager<ApplicationUser> users) : IUserRoles
{
    public async Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return false;

        var account = await users.FindByIdAsync(identityUserId);
        return account is not null && await users.IsInRoleAsync(account, Roles.Admin);
    }
}
