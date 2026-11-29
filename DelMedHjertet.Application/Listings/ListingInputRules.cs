using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Reglerne for de fire felter, brugeren skriver. Bruges af både Opret og Redigér (RS4), så reglerne kun står ét sted.
// Listing tjekker de samme regler igen (A12).
internal static class ListingInputRules
{
    // Samler alle fejl, så brugeren ser dem på én gang.
    public static string[] Validate(string? title, string? description, ListingCategory category, string? city)
    {
        var errors = new List<string>();
        if (!InRange(title, Listing.MinTitleLength, Listing.MaxTitleLength))
            errors.Add($"Titel skal være mellem {Listing.MinTitleLength} og {Listing.MaxTitleLength} tegn.");
        if (!InRange(description, 0, Listing.MaxDescriptionLength))
            errors.Add($"Beskrivelse må højst være {Listing.MaxDescriptionLength} tegn.");
        if (!Enum.IsDefined(category))
            errors.Add("Vælg en gyldig kategori.");
        if (!InRange(city, Listing.MinCityLength, Listing.MaxCityLength))
            errors.Add($"By skal være mellem {Listing.MinCityLength} og {Listing.MaxCityLength} tegn.");
        return [.. errors];
    }

    // Tjekker længden uden mellemrum i enderne og tåler null (A12).
    private static bool InRange(string? value, int min, int max)
    {
        var length = value?.Trim().Length ?? 0;
        return length >= min && length <= max;
    }
}
