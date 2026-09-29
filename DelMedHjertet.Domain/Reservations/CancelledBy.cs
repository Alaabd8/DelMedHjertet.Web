namespace DelMedHjertet.Domain.Reservations;

// Hvem annullerede? Det kan kun være én af de to, så en rolle siger det samme som et bruger-id,
// uden en ny fremmednøgle til brugerne (AR6).
public enum CancelledBy
{
    Reserver = 1,
    Owner = 2
}
