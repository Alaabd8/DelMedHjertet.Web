namespace DelMedHjertet.Application.Reservations;

// Kun det, ejeren og den, der reserverede, må se. IsOwner bruges til "Frigiv annoncen" (AR12).
// Ingen e-mail og ingen bruger-id (RV17).
public record ReservationDetails(string ReservedByName, DateTime CreatedAtUtc, bool IsMine, bool IsOwner);
