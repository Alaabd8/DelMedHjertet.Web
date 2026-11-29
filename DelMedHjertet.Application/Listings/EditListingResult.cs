namespace DelMedHjertet.Application.Listings;

public enum EditListingOutcome
{
    Edited = 1,
    NotFound = 2, // findes ikke, er fjernet af admin, eller er ikke dit (RS2, RS9, RS14). Samme svar med vilje
    Invalid = 3,  // valideringsfejl (RS4)
    Locked = 4    // reserveret eller givet væk (RS5, beslutning 3)
}

public record EditListingResult(EditListingOutcome Outcome, string[] Errors)
{
    public bool Succeeded => Outcome == EditListingOutcome.Edited;

    public static EditListingResult Invalid(params string[] errors) => new(EditListingOutcome.Invalid, errors);

    public static readonly EditListingResult Edited = new(EditListingOutcome.Edited, []);
    public static readonly EditListingResult NotFound =
        new(EditListingOutcome.NotFound, ["Opslaget findes ikke."]);
    public static readonly EditListingResult Locked =
        new(EditListingOutcome.Locked, ["Opslaget er reserveret eller givet væk og kan ikke rettes."]);
}
