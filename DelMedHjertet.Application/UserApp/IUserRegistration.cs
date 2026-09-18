using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.UserApp;

public interface IUserRegistration
{
    // Implementations must save account and profile atomically.
    Task<RegistrationResult> CreateAsync(User profile, string email, string password,
        CancellationToken cancellationToken = default);
}
