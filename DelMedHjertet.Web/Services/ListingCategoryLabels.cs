using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Web.Services;

public static class ListingCategoryLabels
{
    public static string Label(this ListingCategory category) => category switch
    {
        ListingCategory.Mad => "Mad",
        ListingCategory.Toej => "Tøj",
        ListingCategory.Moebler => "Møbler",
        ListingCategory.Elektronik => "Elektronik",
        _ => "Andet"
    };
}
