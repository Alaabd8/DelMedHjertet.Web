namespace DelMedHjertet.Application.Reservations;

// Kun det, ejeren og den, der reserverede, må se. 
public record ReservationDetails(string ReservedByName, DateTime CreatedAtUtc, bool IsMine, bool IsOwner);
