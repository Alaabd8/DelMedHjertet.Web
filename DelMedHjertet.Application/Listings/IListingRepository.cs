using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public interface IListingRepository
{
    Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default);


    Task AddAsync(Listing listing, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take, CancellationToken cancellationToken = default);

    Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default);
    Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default);
}
