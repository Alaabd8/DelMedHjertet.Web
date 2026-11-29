using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Listings;

public class EditListingCommandHandler(
    IUserRepository users,
    IListingRepository listings,
    IReservationRepository reservations)
{
    // identityUserId kommer fra login (tokenet), aldrig fra kommandoen (RS3).
    public async Task<EditListingResult> HandleAsync(string identityUserId, int listingId, EditListingCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Ejerskab tjekkes først, så en fremmed altid får NotFound og ikke kan se, om opslaget findes (RS2).
        var listing = await OwnListing.FindActiveAsync(users, listings, identityUserId, listingId, cancellationToken);
        if (listing is null)
            return EditListingResult.NotFound;

        var errors = ListingInputRules.Validate(command.Title, command.Description, command.Category, command.City);
        if (errors.Length > 0)
            return EditListingResult.Invalid(errors);

        // Den, der har reserveret, sagde ja til tingen, som den var beskrevet ("lokkemad", RS5).
        if (await reservations.GetCurrentForListingAsync(listing.Id, cancellationToken) is not null)
            return EditListingResult.Locked;

        listing.Edit(command.Title, command.Description, command.Category, command.City);
        await listings.UpdateAsync(listing, cancellationToken);
        return EditListingResult.Edited;
    }
}
