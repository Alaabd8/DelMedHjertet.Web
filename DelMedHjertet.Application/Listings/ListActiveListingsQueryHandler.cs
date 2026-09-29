using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public class ListActiveListingsQueryHandler(IListingRepository listings)
{
    // Serveren bestemmer antallet. Klienten kan kun vælge sidetal (GV4).
    public const int PageSize = 12;

    // Højeste side, hvor (side - 1) * 12 stadig kan være et int. Større sidetal giver en tom side uden databasekald.
    public const int MaxPage = int.MaxValue / PageSize;

    // type vælges af den, der kalder: "Gives væk" beder om Offer (F6). "Søges" kan senere bruge samme handler.
    public async Task<ListingPage> HandleAsync(ListingType type, int page, CancellationToken cancellationToken = default)
    {
        if (page < 1)
            page = 1; // GV6

        if (page > MaxPage)
            return new ListingPage([], page, HasPrevious: true, HasNext: false);

        // Henter én ekstra for at vide, om der findes en næste side, uden at tælle hele tabellen.
        var found = await listings.GetActivePageAsync(type, (page - 1) * PageSize, PageSize + 1, cancellationToken);

        var summaries = found
            .Take(PageSize)
            .Select(listing => new ListingSummary(
                listing.Id, listing.Title, listing.Category, listing.City, listing.CreatedAtUtc))
            .ToList();

        return new ListingPage(summaries, page, HasPrevious: page > 1, HasNext: found.Count > PageSize);
    }
}
