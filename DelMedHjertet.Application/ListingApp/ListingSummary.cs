using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.ListingApp;

public sealed record ListingSummary(int Id, string Title, ListingCategory Category, string Description,
    string City, DateOnly PickupDeadline, string OwnerName);
