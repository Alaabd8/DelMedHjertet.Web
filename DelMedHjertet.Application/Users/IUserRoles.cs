namespace DelMedHjertet.Application.Users;

public interface IUserRoles
{
    Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default);
}
