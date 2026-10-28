using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Status set fra admins side (AD6). Fjernede opslag kommer også med, så admin kan se, hvad der er fjernet.
public enum AdminListingStatus
{
    Available = 1,  // ledig (eller en forespørgsel, der stadig søges)
    Reserved = 2,
    GivenAway = 3,
    Removed = 4
}

// Ét opslag på admin-listen. Kun ejerens navn, ingen e-mail eller id'er på ejeren (AD6).
public record AdminListingSummary(
    int Id,
    ListingType Type,
    string Title,
    string City,
    DateTime CreatedAtUtc,
    string OwnerName,
    AdminListingStatus Status);

public record AdminListingPage(IReadOnlyList<AdminListingSummary> Listings, int Page, bool HasPrevious, bool HasNext);
