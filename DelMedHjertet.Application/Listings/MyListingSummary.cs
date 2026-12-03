using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Status set fra ejerens side (MS9).
public enum MyListingStatus
{
    Available = 1,
    Reserved = 2,
    GivenAway = 3,
    Removed = 4
}

// Ét opslag på "Mine opslag". CounterpartName er navnet på den, der har reserveret eller fået tingen.

public record MyListingSummary(
    int Id,
    ListingType Type,
    string Title,
    string City,
    DateTime CreatedAtUtc,
    MyListingStatus Status,
    string? CounterpartName);
