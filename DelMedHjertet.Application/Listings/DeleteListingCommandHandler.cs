using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Listings;

public class DeleteListingCommandHandler(IUserRepository users, IListingRepository listings)
{
    // Sletter rigtigt, fordi det er ejerens egne data (beslutning 2). Virker også, når opslaget er reserveret:
    // databasen sletter reservationerne med (RS8, cascade).
    public async Task<DeleteListingResult> HandleAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await OwnListing.FindActiveAsync(users, listings, identityUserId, listingId, cancellationToken);
        if (listing is null)
            return DeleteListingResult.NotFound;

        await listings.DeleteAsync(listing, cancellationToken);
        return DeleteListingResult.Deleted;
    }
}
