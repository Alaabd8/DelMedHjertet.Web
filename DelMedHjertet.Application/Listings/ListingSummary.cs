using DelMedHjertet.Domain.Listings;

namespace DelMedHjertet.Application.Listings;

// Kun det, et kort i listen viser. Ingen ejer, e-mail eller beskrivelse (GV8).
public record ListingSummary(
    int Id,
    string Title,
    ListingCategory Category,
    string City,
    DateTime CreatedAtUtc);
