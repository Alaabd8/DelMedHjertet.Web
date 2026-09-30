using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Reservations;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Gemmer reservationen. Kaster ListingAlreadyReservedException, hvis databasen allerede har en aktiv
    // reservation for annoncen, fx fordi en anden nåede det samme øjeblik (RV6).
    Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default);

    // Kaster ReservationChangedException, hvis en anden har ændret reservationens status i mellemtiden (X1).
    Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default);
    Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default);

    // Findes der en aktiv reservation for annoncen? (RV5, RV7)
    Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // Er annoncen givet væk, dvs. har den en afhentet reservation? (MA5, MA6)
    Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // Den reservation, der er aktiv eller afhentet, eller null. Indekset sikrer, at der højst er én (MS9).
    Task<Reservation?> GetCurrentForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // Den aktive reservation for annoncen, eller null (RV14, RV15).
    Task<Reservation?> GetActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // Hvor mange aktive reservationer har brugeren? (RV8)
    Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default);
}
