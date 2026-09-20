using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.ListingApp;

public interface IListingRepository
{
    Task AddAsync(Listing listing, CancellationToken cancellationToken = default);

    // Kun annoncer, hvis afhentningsfrist ikke er overskredet, nyeste først.
    Task<IReadOnlyList<ListingSummary>> ListOpenAsync(ListingCategory? category, DateOnly today,
        CancellationToken cancellationToken = default);
}
