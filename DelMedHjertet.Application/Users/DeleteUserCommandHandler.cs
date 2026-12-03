namespace DelMedHjertet.Application.Users;

public class DeleteUserCommandHandler(IUserRoles roles, IUserRepository users)
{
    public async Task<DeleteUserResult> HandleAsync(string identityUserId, int userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId) || !await roles.IsAdminAsync(identityUserId, cancellationToken))
            return DeleteUserResult.Forbidden;

        if (userId <= 0)
            return DeleteUserResult.NotFound;

        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return DeleteUserResult.NotFound;

        // En admin fjernes ved at tage kontoens id af listen i konfigurationen (AD17, Q1).
        if (user.IdentityUserId == identityUserId)
            return DeleteUserResult.CannotDeleteSelf;
        if (await roles.IsAdminAsync(user.IdentityUserId, cancellationToken))
            return DeleteUserResult.CannotDeleteAdmin;

        await users.DeleteAsync(user, cancellationToken);
        return DeleteUserResult.Deleted;
    }
}
