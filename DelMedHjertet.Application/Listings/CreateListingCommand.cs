using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Kun de felter brugeren må sætte. Ejer, status og tidspunkt findes ikke her (A8).
public class CreateListingCommand
{
    public string Title { get; set; } = "";
    public string? Description { get; set; } // frivillig
    public ListingCategory Category { get; set; }
    public string City { get; set; } = "";
}
