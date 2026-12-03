using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Reservations;

public class CancelReservationCommandHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations,
    TimeProvider time)
{
    // identityUserId kommer fra login (tokenet), aldrig fra forespørgslen (AR1).
    public async Task<CancelReservationResult> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        if (listingId <= 0 || string.IsNullOrWhiteSpace(identityUserId))
            return CancelReservationResult.NotFound;

        var user = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        if (user is null || listing is null)
            return CancelReservationResult.NotFound;

        var reservation = await reservations.GetActiveForListingAsync(listingId, cancellationToken);
        if (reservation is null)
            return CancelReservationResult.NotFound; // AR8

        if (user.Id != reservation.ReservedById && user.Id != listing.OwnerId)
            return CancelReservationResult.NotFound;

        reservation.Cancel(user.Id, listing.OwnerId, time.GetUtcNow().UtcDateTime);
        try
        {
            await reservations.UpdateAsync(reservation, cancellationToken);
        }
        catch (ReservationChangedException)
        {
            return CancelReservationResult.NotFound;
        }

        return CancelReservationResult.Cancelled(reservation.CancelledBy!.Value);
    }
}
