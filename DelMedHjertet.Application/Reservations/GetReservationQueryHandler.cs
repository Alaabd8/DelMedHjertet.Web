using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Reservations;

public class GetReservationQueryHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations)
{
    // Returnerer null, hvis der ingen aktiv reservation er, ELLER hvis brugeren hverken er ejer eller den, der
    // reserverede. Kalderen kan ikke se forskel, så en fremmed kan ikke finde ud af noget (RV16, A01).
    // identityUserId kommer fra login (tokenet).
    public async Task<ReservationDetails?> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        if (listingId <= 0 || string.IsNullOrWhiteSpace(identityUserId))
            return null;

        var user = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        if (user is null || listing is null)
            return null;

        var reservation = await reservations.GetActiveForListingAsync(listingId, cancellationToken);
        if (reservation is null)
            return null;

        var isOwner = listing.OwnerId == user.Id;
        var isMine = reservation.ReservedById == user.Id;
        if (!isOwner && !isMine)
            return null; // RV16: kun ejeren og den, der reserverede

        var reservedBy = isMine ? user : await users.GetByIdAsync(reservation.ReservedById, cancellationToken);
        if (reservedBy is null)
            return null;

        return new ReservationDetails(reservedBy.Name, reservation.CreatedAtUtc, isMine, isOwner); // RV15, RV17
    }
}
