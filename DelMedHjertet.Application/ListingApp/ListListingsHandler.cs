using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.ListingApp;

public sealed class ListListingsHandler(IListingRepository listings, TimeProvider clock)
{
    public Task<IReadOnlyList<ListingSummary>> HandleAsync(ListingCategory? category,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        return listings.ListOpenAsync(category, today, cancellationToken);
    }
}
