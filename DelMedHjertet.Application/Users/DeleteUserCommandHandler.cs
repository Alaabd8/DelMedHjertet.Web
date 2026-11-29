namespace DelMedHjertet.Application.Users;

public class DeleteUserCommandHandler(IUserRoles roles, IUserRepository users)
{
    // identityUserId er admin (fra tokenet). userId er den bruger, der skal slettes (AD9).
    public async Task<DeleteUserResult> HandleAsync(string identityUserId, int userId,
        CancellationToken cancellationToken = default)
    {
        // Rollen tjekkes først, så en almindelig bruger ikke kan se, om et bruger-id findes (AD4).
        if (string.IsNullOrWhiteSpace(identityUserId) || !await roles.IsAdminAsync(identityUserId, cancellationToken))
            return DeleteUserResult.Forbidden;

        if (userId <= 0)
            return DeleteUserResult.NotFound;

        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return DeleteUserResult.NotFound;

        // AD10: hverken sig selv eller en anden admin, så den sidste admin ikke kan forsvinde ved et uheld.
        // En admin fjernes ved at tage kontoens id af listen i konfigurationen (AD17, Q1).
        if (user.IdentityUserId == identityUserId)
            return DeleteUserResult.CannotDeleteSelf;
        if (await roles.IsAdminAsync(user.IdentityUserId, cancellationToken))
            return DeleteUserResult.CannotDeleteAdmin;

        // Samme sletning som "Slet konto": konto, profil, opslag og reservationer (AD9).
        await users.DeleteAsync(user, cancellationToken);
        return DeleteUserResult.Deleted;
    }
}
