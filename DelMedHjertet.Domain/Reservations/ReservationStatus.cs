namespace DelMedHjertet.Domain.Reservations;

// Starter ved 1, så en værdi, der ikke er sat (0), aldrig er gyldig.
public enum ReservationStatus
{
    Active = 1,
    Cancelled = 2,
    PickedUp = 3 // tingen er hentet, og annoncen er givet væk
}
