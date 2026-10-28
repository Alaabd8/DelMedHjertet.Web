namespace DelMedHjertet.Application.Listings;

// Kun admin bruger listen, så den har sit eget lille interface i stedet for en ny metode i IListingRepository (ISP).
// Infrastructure henter ejerens navn og status i én forespørgsel. Tjekker ikke rollen. Det gør handleren (AD4).
public interface IAdminListingQueries
{
    // Alle opslag af begge typer og alle statusser, nyeste først, højst take stk.
    Task<IReadOnlyList<AdminListingSummary>> GetListingPageAsync(int skip, int take,
        CancellationToken cancellationToken = default);
}
