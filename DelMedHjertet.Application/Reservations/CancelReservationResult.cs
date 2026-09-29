using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Reservations;

// Kun to udfald: annulleret (200) eller ikke fundet (404). "Ingen reservation" og "ikke din" giver med vilje samme
// svar, så en fremmed ikke kan se forskel (AR4, AR8).
public enum CancelReservationOutcome
{
    Cancelled = 1,
    NotFound = 2
}

public record CancelReservationResult(CancelReservationOutcome Outcome, CancelledBy? CancelledBy, string? Error)
{
    public bool Succeeded => Outcome == CancelReservationOutcome.Cancelled;

    public static CancelReservationResult Cancelled(CancelledBy by) =>
        new(CancelReservationOutcome.Cancelled, by, null);

    public static readonly CancelReservationResult NotFound =
        new(CancelReservationOutcome.NotFound, null, "Der er ingen aktiv reservation på annoncen.");
}
