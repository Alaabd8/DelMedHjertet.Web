using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public interface IListingRepository
{
    Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Gemmer annoncen. Bagefter har listing.Id databasens værdi.
    Task AddAsync(Listing listing, CancellationToken cancellationToken = default);

    // Kun aktive opslag af den valgte type, nyeste først (GV2, GV7, F6).
    // Kun opslag har en liste, derfor findes den ikke i IUserRepository.
    Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
        CancellationToken cancellationToken = default);

    // Ejerens egne opslag af begge typer, nyeste først, højst take stk. (MS9, MS10)
    Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take, CancellationToken cancellationToken = default);

    // Tjekker ikke ejerskab. Handleren skal sikre, at kun ejeren ændrer eller sletter (A01).
    Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default);
    Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default);
}
