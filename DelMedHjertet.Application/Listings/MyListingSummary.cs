using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Status set fra ejerens side (MS9).
public enum MyListingStatus
{
    Available = 1,  // ledig (eller en forespørgsel, der stadig søges)
    Reserved = 2,
    GivenAway = 3,
    Removed = 4     // fjernet af admin (AD7)
}

// Ét opslag på "Mine opslag". CounterpartName er navnet på den, der har reserveret eller fået tingen.
// Ejeren må se det (RV15, Y2). Ingen e-mail og ingen bruger-id.
public record MyListingSummary(
    int Id,
    ListingType Type,
    string Title,
    string City,
    DateTime CreatedAtUtc,
    MyListingStatus Status,
    string? CounterpartName);
