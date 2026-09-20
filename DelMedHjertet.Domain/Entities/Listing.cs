using DelMedHjertet.Domain;

namespace DelMedHjertet.Domain.Entities;

// En ting, der gives gratis væk. Reglerne ligger her, så de gælder uanset hvem der opretter annoncen.
public sealed class Listing : EntityBase
{
    public const int MaxTitleLength = 100;
    public const int MaxDescriptionLength = 2000;
    public const int MaxCityLength = 100;

    public string Title { get; private set; } = "";
    public ListingCategory Category { get; private set; }
    public string Description { get; private set; } = "";
    public string City { get; private set; } = "";
    public DateOnly PickupDeadline { get; private set; }
    public int OwnerId { get; private set; }

    private Listing() { } // EF Core

    public Listing(int ownerId, string title, ListingCategory category, string description,
        string city, DateOnly pickupDeadline, DateOnly today)
    {
        if (ownerId <= 0)
            throw new DomainValidationException("Annoncen skal have en ejer.");
        if (!Enum.IsDefined(category))
            throw new DomainValidationException("Vælg en gyldig kategori.");
        if (pickupDeadline < today)
            throw new DomainValidationException("Afhentningsfristen må ikke ligge i fortiden.");

        OwnerId = ownerId;
        Title = RequireText(title, MaxTitleLength, "Titel");
        Category = category;
        Description = RequireText(description, MaxDescriptionLength, "Beskrivelse");
        City = RequireText(city, MaxCityLength, "By");
        PickupDeadline = pickupDeadline;
    }

    private static string RequireText(string? value, int maxLength, string label)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
            throw new DomainValidationException($"{label} skal være mellem 1 og {maxLength} tegn.");
        return trimmed;
    }
}
