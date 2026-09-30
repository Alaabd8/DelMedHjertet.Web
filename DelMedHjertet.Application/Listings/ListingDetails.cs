using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Kun det, siden må vise. Ejerens ID, IdentityUserId og e-mail er her med vilje ikke (S2).
public record ListingDetails(
    int Id,
    ListingType Type, // gives væk eller søges (F5)
    string Title,
    string Description,
    ListingCategory Category,
    string City,
    DateTime CreatedAtUtc,
    string OwnerName,
    bool IsReserved,  // RV7. Hvem der reserverede, sendes ikke ud
    bool IsGivenAway,  // MA5: tingen er hentet
    bool IsMine);      // MS11: kun sand for ejeren selv. Ejerens id sendes stadig ikke ud (S2)
