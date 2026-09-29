namespace DelMedHjertet.Application.Reservations;

// Kun det, ejeren og den, der reserverede, må se: navn, tidspunkt, og om man selv er den, der reserverede (IsMine)
// eller ejeren (IsOwner). IsOwner bruges til knappen "Frigiv annoncen" (AR12). Ingen e-mail og ingen bruger-id (RV17).
public record ReservationDetails(string ReservedByName, DateTime CreatedAtUtc, bool IsMine, bool IsOwner);
