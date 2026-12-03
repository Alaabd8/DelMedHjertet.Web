using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Web.Listings;

public static class ListingTypeText
{
    public static string Danish(ListingType type) => type switch
    {
        ListingType.Offer => "Gives væk",
        ListingType.Wanted => "Søges",
        _ => "Ukendt"
    };
}
