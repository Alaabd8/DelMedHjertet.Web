namespace DelMedHjertet.Application.Listings;

// Én side af listen, og om der findes en forrige og en næste side (GV5).
public record ListingPage(IReadOnlyList<ListingSummary> Listings, int Page, bool HasPrevious, bool HasNext);
