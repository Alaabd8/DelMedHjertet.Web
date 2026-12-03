using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Reservations;

public class ReserveListingCommandHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations,
    TimeProvider time)
{
    public const int MaxActiveReservationsPerUser = 3; // RV8

    // identityUserId kommer fra login (tokenet), aldrig fra forespørgslen (RV2).
    public async Task<ReserveListingResult> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        if (listingId <= 0)
            return ReserveListingResult.NotFound; // RV10

        var user = string.IsNullOrWhiteSpace(identityUserId)
            ? null
            : await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        if (user is null)
            return ReserveListingResult.NotAllowed("Din profil blev ikke fundet. Log ind igen.");

        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        if (listing is null || listing.Status != ListingStatus.Active)
            return ReserveListingResult.NotFound; // RV10

        // Pæne beskeder først. Reservation.Create tjekker de samme regler igen (dybdeforsvar).
        if (listing.Type != ListingType.Offer)
            return ReserveListingResult.NotAllowed("Kun annoncer kan reserveres."); // RV3
        if (listing.OwnerId == user.Id)
            return ReserveListingResult.NotAllowed("Du kan ikke reservere din egen annonce."); // RV4
        if (await reservations.HasPickedUpForListingAsync(listing.Id, cancellationToken))
            return ReserveListingResult.GivenAway; // MA6
        var active = await reservations.GetActiveForListingAsync(listing.Id, cancellationToken);
        if (active is not null)
            return OwnOrAlreadyReserved(active, user.Id); // RV5, RV14
        if (await reservations.CountActiveByUserAsync(user.Id, cancellationToken) >= MaxActiveReservationsPerUser)
            return ReserveListingResult.NotAllowed(
                $"Du kan højst have {MaxActiveReservationsPerUser} aktive reservationer."); // RV8

        var reservation = Reservation.Create(listing, user.Id, time.GetUtcNow().UtcDateTime);
        try
        {
            await reservations.AddAsync(reservation, cancellationToken);
        }
        catch (ListingAlreadyReservedException)
        {
            // Nogen nåede at reservere mellem tjekket og gemningen, og databasen afgjorde det (RV6). Det kan være
            // brugeren selv med et dobbeltklik (RV14). Er der ingen aktiv, blev annoncen givet væk imens (MA6).
            var winner = await reservations.GetActiveForListingAsync(listing.Id, cancellationToken);
            if (winner is not null)
                return OwnOrAlreadyReserved(winner, user.Id);
            return await reservations.HasPickedUpForListingAsync(listing.Id, cancellationToken)
                ? ReserveListingResult.GivenAway
                : ReserveListingResult.AlreadyReserved;
        }
        catch (ListingDeletedException)
        {
            // K2: ejeren slettede opslaget i samme øjeblik. Samme svar, som hvis det allerede var væk (RV10).
            return ReserveListingResult.NotFound;
        }

        return ReserveListingResult.Reserved(reservation.Id);
    }

    // RV14: brugerens egen reservation er en succes (fx dobbeltklik), en andens er "allerede reserveret".
    private static ReserveListingResult OwnOrAlreadyReserved(Reservation active, int userId) =>
        active.ReservedById == userId
            ? ReserveListingResult.Reserved(active.Id)
            : ReserveListingResult.AlreadyReserved;
}
