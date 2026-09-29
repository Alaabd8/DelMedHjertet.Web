namespace DelMedHjertet.Domain.Reservations;

// Kun Active indtil videre. "Annullér" og "Markér som afhentet" tilføjer Cancelled og PickedUp.
// Starter ved 1, så en værdi, der ikke er sat (0), aldrig er gyldig.
public enum ReservationStatus
{
    Active = 1
}
