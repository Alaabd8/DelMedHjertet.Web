namespace DelMedHjertet.Application.Listings;

public enum RemoveListingOutcome
{
    Removed = 1,
    NotFound = 2,  // findes ikke eller er allerede fjernet
    Forbidden = 3  // den, der spørger, er ikke admin (AD3, AD4)
}

public record RemoveListingResult(RemoveListingOutcome Outcome, bool ReservationCancelled, string? Error)
{
    public bool Succeeded => Outcome == RemoveListingOutcome.Removed;

    public static RemoveListingResult Removed(bool reservationCancelled) =>
        new(RemoveListingOutcome.Removed, reservationCancelled, null);

    public static readonly RemoveListingResult NotFound =
        new(RemoveListingOutcome.NotFound, false, "Opslaget findes ikke eller er allerede fjernet.");
    public static readonly RemoveListingResult Forbidden =
        new(RemoveListingOutcome.Forbidden, false, "Ingen adgang.");
}
