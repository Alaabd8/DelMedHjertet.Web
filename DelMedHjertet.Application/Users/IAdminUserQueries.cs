namespace DelMedHjertet.Application.Users;

// Eget lille interface, fordi kun admin bruger listen (ISP). E-mailen ligger i Identity, derfor samler
// Infrastructure det i én forespørgsel. Tjekker ikke rollen. Det gør handleren (AD4).
public interface IAdminUserQueries
{
    Task<IReadOnlyList<AdminUserSummary>> GetUserPageAsync(int skip, int take,
        CancellationToken cancellationToken = default);
}
