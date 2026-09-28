using DelMedHjertet.Application.Listings;

namespace DelMedHjertet.Web.Listings;

// Svaret fra ListingApiClient.GetAsync. Siden skal kende forskel på "findes ikke" og "noget gik galt" (S3, S7).
public record ListingLookup(ListingDetails? Listing, bool Failed)
{
    public static ListingLookup Found(ListingDetails listing) => new(listing, false);
    public static readonly ListingLookup NotFound = new(null, false);
    public static readonly ListingLookup Error = new(null, true);
}
