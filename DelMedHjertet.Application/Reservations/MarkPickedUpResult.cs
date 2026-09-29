namespace DelMedHjertet.Application.Reservations;

// Kun to udfald: hentet (200) eller ikke fundet (404). "Ingen aktiv reservation" og "du er ikke ejeren" giver med vilje
// samme svar, så hverken den, der reserverede, eller en fremmed kan se forskel (MA2, MA3).
public enum MarkPickedUpOutcome
{
    PickedUp = 1,
    NotFound = 2
}

public record MarkPickedUpResult(MarkPickedUpOutcome Outcome, string? Error)
{
    public bool Succeeded => Outcome == MarkPickedUpOutcome.PickedUp;

    public static readonly MarkPickedUpResult PickedUp = new(MarkPickedUpOutcome.PickedUp, null);

    public static readonly MarkPickedUpResult NotFound =
        new(MarkPickedUpOutcome.NotFound, "Der er ingen aktiv reservation på annoncen.");
}
