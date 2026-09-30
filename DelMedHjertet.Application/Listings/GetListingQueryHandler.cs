using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public class GetListingQueryHandler(
    IListingRepository listings,
    IUserRepository users,
    IReservationRepository reservations)
{
    // Returnerer null, hvis annoncen ikke må vises. Kalderen skelner ikke mellem årsagerne (S3, S4, S5).
    // viewerIdentityUserId er den, der kigger (fra tokenet), eller null for anonyme. Den bruges kun til IsMine (MS11).
    public async Task<ListingDetails?> HandleAsync(int id, string? viewerIdentityUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return null;

        var listing = await listings.GetByIdAsync(id, cancellationToken);
        if (listing is null || listing.Status != ListingStatus.Active)
            return null;

        var owner = await users.GetByIdAsync(listing.OwnerId, cancellationToken);
        if (owner is null)
            return null;

        // Den, der kigger, er ejeren, hvis identiteten fra tokenet er ejerens. Anonyme er aldrig ejere.
        var isMine = !string.IsNullOrWhiteSpace(viewerIdentityUserId) && owner.IdentityUserId == viewerIdentityUserId;

        return new ListingDetails(listing.Id, listing.Type, listing.Title, listing.Description, listing.Category,
            listing.City, listing.CreatedAtUtc, owner.Name,
            await reservations.HasActiveForListingAsync(listing.Id, cancellationToken),
            await reservations.HasPickedUpForListingAsync(listing.Id, cancellationToken),
            isMine);
    }
}
