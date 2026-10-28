namespace DelMedHjertet.Application.Users;

// Kun admin bruger listen, så den har sit eget lille interface i stedet for en ny metode i IUserRepository (ISP).
// E-mailen ligger i Identity og ikke i profilen, derfor samler Infrastructure det i én forespørgsel.
// Tjekker ikke rollen. Det gør handleren (AD4).
public interface IAdminUserQueries
{
    // Alle brugere sorteret efter navn, højst take stk.
    Task<IReadOnlyList<AdminUserSummary>> GetUserPageAsync(int skip, int take,
        CancellationToken cancellationToken = default);
}
