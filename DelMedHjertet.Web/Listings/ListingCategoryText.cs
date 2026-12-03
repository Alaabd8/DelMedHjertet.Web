using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Web.Listings;

public static class ListingCategoryText
{
    public static string Danish(ListingCategory category) => category switch
    {
        ListingCategory.Food => "Mad",
        ListingCategory.Clothes => "Tøj",
        ListingCategory.Furniture => "Møbler",
        ListingCategory.Electronics => "Elektronik",
        ListingCategory.Other => "Andet",
        _ => "Ukendt"
    };
}
