using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

public class CreateListingCommandHandler(IUserRepository users, IListingRepository listings, TimeProvider time)
{
    // identityUserId kommer fra login (tokenet), aldrig fra kommandoen (A2).
    // type kommer fra det endpoint, der kalder (annonce eller forespørgsel), aldrig fra kommandoen (F2).
    public async Task<CreateListingResult> HandleAsync(string identityUserId, ListingType type,
        CreateListingCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = Validate(command);
        if (errors.Length > 0)
            return CreateListingResult.Failure(errors);

        var owner = string.IsNullOrWhiteSpace(identityUserId)
            ? null
            : await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        if (owner is null)
            return CreateListingResult.Failure("Din profil blev ikke fundet. Log ind igen.");

        var listing = new Listing(owner.Id, type, command.Title, command.Description, command.Category, command.City,
            time.GetUtcNow().UtcDateTime);
        await listings.AddAsync(listing, cancellationToken);
        return new CreateListingResult(listing.Id, []);
    }

    // Samler alle fejl, så brugeren ser dem på én gang. Listing tjekker de samme regler igen (A12).
    private static string[] Validate(CreateListingCommand command)
    {
        var errors = new List<string>();
        if (!InRange(command.Title, Listing.MinTitleLength, Listing.MaxTitleLength))
            errors.Add($"Titel skal være mellem {Listing.MinTitleLength} og {Listing.MaxTitleLength} tegn.");
        if (!InRange(command.Description, 0, Listing.MaxDescriptionLength))
            errors.Add($"Beskrivelse må højst være {Listing.MaxDescriptionLength} tegn.");
        if (!Enum.IsDefined(command.Category))
            errors.Add("Vælg en gyldig kategori.");
        if (!InRange(command.City, Listing.MinCityLength, Listing.MaxCityLength))
            errors.Add($"By skal være mellem {Listing.MinCityLength} og {Listing.MaxCityLength} tegn.");
        return [.. errors];
    }

    private static bool InRange(string? value, int min, int max) // InRange bruges til at tjekke længden af en tekststreng, og den håndterer null-værdier korrekt (A12).
    {
        var length = value?.Trim().Length ?? 0;
        return length >= min && length <= max;
    }
}
