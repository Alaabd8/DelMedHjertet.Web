namespace DelMedHjertet.Application.Users;

// Én bruger på admin-listen (AD8). Kun det, admin har brug for: ingen adgangskode, hash eller sikkerhedsstempel.
// IsAdmin bruges til at skjule "Slet" på admins (AD10).
public record AdminUserSummary(
    int Id,
    string Name,
    string Email,
    int ListingCount,
    bool IsAdmin);

public record AdminUserPage(IReadOnlyList<AdminUserSummary> Users, int Page, bool HasPrevious, bool HasNext);
