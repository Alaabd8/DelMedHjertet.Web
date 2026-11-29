using DelMedHjertet.Domain.Shared;

namespace DelMedHjertet.Domain.Listings;

public class Listing : EntityBase
{
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 100;
    public const int MaxDescriptionLength = 2000;
    public const int MinCityLength = 2;
    public const int MaxCityLength = 60;

    public int OwnerId { get; private set; }
    public ListingType Type { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public ListingCategory Category { get; private set; }
    public string City { get; private set; } = "";
    public ListingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Listing() { } // EF Core

    // Ejer, type, status og tidspunkt sættes her og kan ikke ændres udefra (A2, A7, F3).
    public Listing(int ownerId, ListingType type, string title, string? description, ListingCategory category,
        string city, DateTime createdAtUtc)
    {
        if (ownerId <= 0)
            throw new ArgumentException("Ugyldig ejer.", nameof(ownerId));
        if (!Enum.IsDefined(type))
            throw new ArgumentException("Ugyldig type.", nameof(type));
        if (!Enum.IsDefined(category))
            throw new ArgumentException("Vælg en gyldig kategori.", nameof(category));
        if (createdAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Tidspunktet skal være i UTC.", nameof(createdAtUtc));

        OwnerId = ownerId;
        Type = type;
        Title = ValidText(title, MinTitleLength, MaxTitleLength, "Titel", nameof(title));
        Description = ValidDescription(description);
        Category = category;
        City = ValidText(city, MinCityLength, MaxCityLength, "By", nameof(city));
        Status = ListingStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    // Ejeren retter sit opslag (RS4, RS6). Samme regler som ved oprettelse. Alt tjekkes, før noget ændres, så en fejl
    // ikke efterlader et halvt rettet opslag. Ejer, type, status og tidspunkt kan ikke ændres her (RS3). Et fjernet
    // opslag kan ikke rettes (RS9). Om opslaget er reserveret (RS5), og hvem der er ejer (RS2), afgøres i Application,
    // fordi Listing ikke kender reservationer eller login.
    public void Edit(string title, string? description, ListingCategory category, string city)
    {
        if (Status != ListingStatus.Active)
            throw new InvalidOperationException("Kun et aktivt opslag kan rettes.");
        if (!Enum.IsDefined(category))
            throw new ArgumentException("Vælg en gyldig kategori.", nameof(category));

        var validTitle = ValidText(title, MinTitleLength, MaxTitleLength, "Titel", nameof(title));
        var validDescription = ValidDescription(description);
        var validCity = ValidText(city, MinCityLength, MaxCityLength, "By", nameof(city));

        Title = validTitle;
        Description = validDescription;
        Category = category;
        City = validCity;
    }

    // Blød sletning (AD7, beslutning 4): opslaget får status Removed i stedet for at blive slettet, så der er spor af
    // det. Hvem der må fjerne, afgøres i Application (AD4). Domænet kender ikke roller.
    public void Remove()
    {
        if (Status == ListingStatus.Removed)
            throw new InvalidOperationException("Opslaget er allerede fjernet.");

        Status = ListingStatus.Removed;
    }

    // Beskrivelse er frivillig. Tom tekst gemmes som "" og ikke som null.
    private static string ValidDescription(string? description)
    {
        var trimmed = description?.Trim() ?? "";
        if (trimmed.Length > MaxDescriptionLength)
            throw new ArgumentException($"Beskrivelse må højst være {MaxDescriptionLength} tegn.",
                nameof(description));
        return trimmed;
    }

    // Trimmer først og tjekker derefter længden, så mellemrum ikke tæller med.
    private static string ValidText(string? value, int min, int max, string label, string paramName)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length < min || trimmed.Length > max)
            throw new ArgumentException($"{label} skal være mellem {min} og {max} tegn.", paramName);
        return trimmed;
    }
}
