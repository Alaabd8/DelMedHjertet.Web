using System.ComponentModel.DataAnnotations;
using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Web.Listings;

// Felterne i formularen til Opret og Redigér, så reglerne kun står ét sted i Web (RS4).
// Kun for brugervenlighed. API'et og Domain validerer altid igen (A12).
public sealed class ListingFormModel
{
    [Required(ErrorMessage = "Skriv en titel.")]
    [StringLength(Listing.MaxTitleLength, MinimumLength = Listing.MinTitleLength,
        ErrorMessage = "Titlen skal være mellem {2} og {1} tegn.")]
    public string Title { get; set; } = "";

    [StringLength(Listing.MaxDescriptionLength, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vælg en kategori.")]
    public ListingCategory? Category { get; set; }

    [Required(ErrorMessage = "Skriv en by.")]
    [StringLength(Listing.MaxCityLength, MinimumLength = Listing.MinCityLength,
        ErrorMessage = "Byen skal være mellem {2} og {1} tegn.")]
    public string City { get; set; } = "";
}
