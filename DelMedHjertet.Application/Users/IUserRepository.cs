using DelMedHjertet.Domain.Users;

namespace DelMedHjertet.Application.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);

    // Sletter både profilen og Identity-kontoen.
    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
