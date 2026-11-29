namespace DelMedHjertet.Application.Listings;

// Kun to udfald: slettet (200) eller ikke fundet (404). "Findes ikke", "fjernet af admin" og "ikke dit" giver med
// vilje samme svar (RS2, RS9, RS14).
public enum DeleteListingOutcome
{
    Deleted = 1,
    NotFound = 2
}

public record DeleteListingResult(DeleteListingOutcome Outcome, string? Error)
{
    public bool Succeeded => Outcome == DeleteListingOutcome.Deleted;

    public static readonly DeleteListingResult Deleted = new(DeleteListingOutcome.Deleted, null);
    public static readonly DeleteListingResult NotFound = new(DeleteListingOutcome.NotFound, "Opslaget findes ikke.");
}
