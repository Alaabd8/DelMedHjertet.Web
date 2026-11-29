namespace DelMedHjertet.Application.Listings;

// Eget lille interface, fordi kun admin bruger listen (ISP). Tjekker ikke rollen. Det gør handleren (AD4).
public interface IAdminListingQueries
{
    // Alle opslag af begge typer og alle statusser, nyeste først, højst take stk.
    Task<IReadOnlyList<AdminListingSummary>> GetListingPageAsync(int skip, int take,
        CancellationToken cancellationToken = default);
}
