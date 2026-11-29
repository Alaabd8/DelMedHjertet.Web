using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Kun de felter ejeren må rette. Ejer, type, status og tidspunkt findes ikke her, så de kan ikke sendes med (RS3).
public class EditListingCommand
{
    public string Title { get; set; } = "";
    public string? Description { get; set; } // frivillig
    public ListingCategory Category { get; set; }
    public string City { get; set; } = "";
}
