namespace DelMedHjertet.Application.Listings;

public record CreateListingResult(int? ListingId, string[] Errors)
{
    public bool Succeeded => ListingId is not null && Errors.Length == 0;
    public static CreateListingResult Failure(params string[] errors) => new(null, errors);
}
