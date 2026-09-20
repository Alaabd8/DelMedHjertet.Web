using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.ListingApp;

public sealed class CreateListingCommand
{
    public string Title { get; set; } = "";
    public ListingCategory Category { get; set; }
    public string Description { get; set; } = "";
    public string City { get; set; } = "";
    public DateOnly PickupDeadline { get; set; }
}
