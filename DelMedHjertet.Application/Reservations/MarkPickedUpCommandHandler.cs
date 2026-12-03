using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Reservations;

public class MarkPickedUpCommandHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations,
    TimeProvider time)
{
    // identityUserId kommer fra login (tokenet), aldrig fra forespørgslen (MA1).
    public async Task<MarkPickedUpResult> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        if (listingId <= 0 || string.IsNullOrWhiteSpace(identityUserId))
            return MarkPickedUpResult.NotFound;

        var user = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        if (user is null || listing is null)
            return MarkPickedUpResult.NotFound;

        var reservation = await reservations.GetActiveForListingAsync(listingId, cancellationToken);
        if (reservation is null)
            return MarkPickedUpResult.NotFound;

        if (user.Id != listing.OwnerId)
            return MarkPickedUpResult.NotFound;

        reservation.MarkPickedUp(user.Id, listing.OwnerId, time.GetUtcNow().UtcDateTime);
        try
        {
            await reservations.UpdateAsync(reservation, cancellationToken);
        }
        catch (ReservationChangedException)
        {
            return MarkPickedUpResult.NotFound;
        }

        return MarkPickedUpResult.PickedUp;
    }
}
