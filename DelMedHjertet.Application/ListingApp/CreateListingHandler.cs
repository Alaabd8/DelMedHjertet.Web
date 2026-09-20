using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Domain;
using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.ListingApp;

public sealed class CreateListingHandler(
    IUserProfiles profiles, IListingRepository listings, TimeProvider clock)
{
    public async Task<ListingResult> HandleAsync(string identityUserId, CreateListingCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ListingResult.Failure("Du skal være logget ind.");

        var ownerId = await profiles.FindProfileIdAsync(identityUserId, cancellationToken);
        if (ownerId is null)
            return ListingResult.Failure("Din profil blev ikke fundet.");

        Listing listing;
        try
        {
            var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
            listing = new Listing(ownerId.Value, command.Title, command.Category, command.Description,
                command.City, command.PickupDeadline, today);
        }
        catch (DomainValidationException exception)
        {
            return ListingResult.Failure(exception.Message);
        }

        await listings.AddAsync(listing, cancellationToken);
        return new ListingResult(listing.Id, []);
    }
}
