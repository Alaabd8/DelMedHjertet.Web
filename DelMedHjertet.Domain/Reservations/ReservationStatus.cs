namespace DelMedHjertet.Domain.Reservations;

// "Markér som afhentet" tilføjer PickedUp.
// Starter ved 1, så en værdi, der ikke er sat (0), aldrig er gyldig.
public enum ReservationStatus
{
    Active = 1,
    Cancelled = 2
}
