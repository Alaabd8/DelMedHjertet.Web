using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Listings;

public class ListMyListingsQueryHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations)
{
    public const int MaxListings = 50; // beslutning 5

    // Kun den indloggede brugers egne opslag. Brugeren kommer fra tokenet, og der er intet id at ændre (MS10).
    // Returnerer null, hvis brugeren ikke har en profil.
    public async Task<IReadOnlyList<MyListingSummary>?> HandleAsync(string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return null;

        var owner = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        if (owner is null)
            return null;

        var mine = await listings.GetByOwnerAsync(owner.Id, MaxListings, cancellationToken);
        var result = new List<MyListingSummary>(mine.Count);
        foreach (var listing in mine)
        {
            // AD7: ejeren ser, at admin har fjernet opslaget. Reservationen er ikke længere relevant.
            if (listing.Status == ListingStatus.Removed)
            {
                result.Add(new MyListingSummary(listing.Id, listing.Type, listing.Title, listing.City,
                    listing.CreatedAtUtc, MyListingStatus.Removed, null));
                continue;
            }

            // Højst én reservation pr. annonce er aktiv eller afhentet (det filtrerede indeks), så der er højst én.
            var current = await reservations.GetCurrentForListingAsync(listing.Id, cancellationToken);
            var status = current?.Status switch
            {
                ReservationStatus.Active => MyListingStatus.Reserved,
                ReservationStatus.PickedUp => MyListingStatus.GivenAway,
                _ => MyListingStatus.Available
            };
            var counterpart = current is null
                ? null
                : (await users.GetByIdAsync(current.ReservedById, cancellationToken))?.Name;

            result.Add(new MyListingSummary(listing.Id, listing.Type, listing.Title, listing.City,
                listing.CreatedAtUtc, status, counterpart));
        }

        return result;
    }
}
