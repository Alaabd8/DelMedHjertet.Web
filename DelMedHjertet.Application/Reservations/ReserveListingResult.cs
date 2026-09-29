namespace DelMedHjertet.Application.Reservations;

// Udfaldet bestemmer API'ets statuskode: Reserved 200, NotAllowed 400, NotFound 404, AlreadyReserved 409.
public enum ReserveListingOutcome
{
    Reserved = 1,
    NotFound = 2,
    NotAllowed = 3,
    AlreadyReserved = 4
}

public record ReserveListingResult(ReserveListingOutcome Outcome, int? ReservationId, string? Error)
{
    public bool Succeeded => Outcome == ReserveListingOutcome.Reserved;

    public static ReserveListingResult Reserved(int reservationId) =>
        new(ReserveListingOutcome.Reserved, reservationId, null);

    public static readonly ReserveListingResult NotFound =
        new(ReserveListingOutcome.NotFound, null, "Annoncen findes ikke.");

    public static readonly ReserveListingResult AlreadyReserved =
        new(ReserveListingOutcome.AlreadyReserved, null, "Annoncen er allerede reserveret.");

    // MA6: også 409 (konflikt med annoncens tilstand), men med en besked, der siger hvorfor.
    public static readonly ReserveListingResult GivenAway =
        new(ReserveListingOutcome.AlreadyReserved, null, "Annoncen er givet væk.");

    public static ReserveListingResult NotAllowed(string error) =>
        new(ReserveListingOutcome.NotAllowed, null, error);
}
