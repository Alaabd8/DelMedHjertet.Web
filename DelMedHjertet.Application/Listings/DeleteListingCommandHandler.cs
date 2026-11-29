using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Listings;

public class DeleteListingCommandHandler(IUserRepository users, IListingRepository listings)
{
    // identityUserId kommer fra login (tokenet). Opslaget slettes rigtigt, ikke kun skjult, fordi det er ejerens egne
    // data (beslutning 2, GDPR art. 17). Det virker også, når opslaget er reserveret eller givet væk (RS8): databasen
    // sletter reservationerne på opslaget med (cascade).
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
