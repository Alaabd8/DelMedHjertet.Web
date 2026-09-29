using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public interface IListingRepository
{
    Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Gemmer annoncen. Bagefter har listing.Id databasens værdi.
    Task AddAsync(Listing listing, CancellationToken cancellationToken = default);

    // Kun aktive annoncer, nyeste først (GV2, GV7). Kun annoncer har en liste, derfor findes den ikke i IUserRepository.
    Task<IReadOnlyList<Listing>> GetActivePageAsync(int skip, int take, CancellationToken cancellationToken = default);

    // Tjekker ikke ejerskab. Handleren skal sikre, at kun ejeren ændrer eller sletter (A01).
    Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default);
    Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default);
}
