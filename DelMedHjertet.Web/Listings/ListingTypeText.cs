using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Web.Listings;

// Danske navne til siden. Domain bruger engelske navne i koden.
public static class ListingTypeText
{
    public static string Danish(ListingType type) => type switch
    {
        ListingType.Offer => "Gives væk",
        ListingType.Wanted => "Søges",
        _ => "Ukendt"
    };
}
