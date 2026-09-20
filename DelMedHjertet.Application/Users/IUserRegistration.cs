using DelMedHjertet.Domain.Users;

namespace DelMedHjertet.Application.Users;

public interface IUserRegistration
{
    // Implementations must save account and profile atomically.
    Task<RegistrationResult> CreateAsync(User profile, string email, string password,
        CancellationToken cancellationToken = default);
}
