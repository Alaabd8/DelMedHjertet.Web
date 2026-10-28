using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public class RemoveListingCommandHandler(
    IUserRoles roles,
    IListingRepository listings,
    IReservationRepository reservations,
    TimeProvider time)
{
    // identityUserId er admin (fra tokenet). Opslaget slettes ikke, det får status Removed (AD7, beslutning 4).
    public async Task<RemoveListingResult> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        // Rollen tjekkes først, så en almindelig bruger ikke kan se, om et opslag findes (AD4).
        if (string.IsNullOrWhiteSpace(identityUserId) || !await roles.IsAdminAsync(identityUserId, cancellationToken))
            return RemoveListingResult.Forbidden;

        if (listingId <= 0)
            return RemoveListingResult.NotFound;

        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        if (listing is null || listing.Status == ListingStatus.Removed)
            return RemoveListingResult.NotFound;

        // Opslaget fjernes først, så ingen kan nå at reservere det, mens den aktive reservation annulleres.
        listing.Remove();
        await listings.UpdateAsync(listing, cancellationToken);

        // AD7: en aktiv reservation annulleres. En afhentet reservation står, så historikken bevares.
        var active = await reservations.GetActiveForListingAsync(listing.Id, cancellationToken);
        if (active is null)
            return RemoveListingResult.Removed(reservationCancelled: false);

        active.CancelByAdmin(time.GetUtcNow().UtcDateTime);
        try
        {
            await reservations.UpdateAsync(active, cancellationToken);
        }
        catch (ReservationChangedException)
        {
            // X1: en af parterne annullerede eller markerede som hentet i samme øjeblik og nåede først.
            // Opslaget er stadig fjernet, og der er ikke længere en aktiv reservation at annullere.
            return RemoveListingResult.Removed(reservationCancelled: false);
        }

        return RemoveListingResult.Removed(reservationCancelled: true);
    }
}
