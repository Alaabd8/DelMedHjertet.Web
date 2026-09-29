namespace DelMedHjertet.Application.Reservations;

// Kun det, ejeren og den, der reserverede, må se: navn, tidspunkt, og om det er ens egen reservation (RV17).
// Ingen e-mail og ingen bruger-id.
public record ReservationDetails(string ReservedByName, DateTime CreatedAtUtc, bool IsMine);
