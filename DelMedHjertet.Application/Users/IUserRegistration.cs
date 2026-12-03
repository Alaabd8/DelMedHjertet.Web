using DelMedHjertet.Domain.Users;

namespace DelMedHjertet.Application.Users;

public interface IUserRegistration
{
    // Konto og profil skal gemmes samlet: enten begge eller ingen af dem.
    Task<RegistrationResult> CreateAsync(User profile, string email, string password,
        CancellationToken cancellationToken = default);
}
