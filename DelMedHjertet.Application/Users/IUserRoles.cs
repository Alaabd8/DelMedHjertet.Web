namespace DelMedHjertet.Application.Users;

// Application siger, hvad den har brug for. Infrastructure svarer ud fra Identity (Dependency Inversion).
// Spørger databasen hver gang, så en fjernet rolle virker med det samme og ikke først, når tokenet udløber (AD5).
public interface IUserRoles
{
    Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default);
}
