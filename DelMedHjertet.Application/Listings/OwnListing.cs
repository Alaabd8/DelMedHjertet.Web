using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Ejerskabstjekket for Redigér og Slet. Står ét sted, så de to handlere ikke kan få forskellige regler.
internal static class OwnListing
{
    // Opslaget, hvis det findes, er aktivt og tilhører brugeren. Ellers null. "Findes ikke", "fjernet af admin" og
    // "ikke dit" giver med vilje samme svar, så en fremmed ikke kan se, om et opslag findes (RS2, RS9, RS14).
    public static async Task<Listing?> FindActiveAsync(IUserRepository users, IListingRepository listings,
        string identityUserId, int listingId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identityUserId) || listingId <= 0)
            return null;

        var user = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        if (user is null)
            return null;

        var listing = await listings.GetByIdAsync(listingId, cancellationToken);
        return listing is not null && listing.OwnerId == user.Id && listing.Status == ListingStatus.Active
            ? listing
            : null;
    }
}
