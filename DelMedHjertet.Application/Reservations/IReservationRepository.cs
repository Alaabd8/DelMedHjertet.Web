using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Reservations;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Kaster ListingAlreadyReservedException, hvis databasen allerede har en aktiv reservation (RV6), og
    // ListingDeletedException, hvis opslaget blev slettet i samme øjeblik (K2).
    Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default);

    // Kaster ReservationChangedException, hvis en anden har ændret reservationens status i mellemtiden (X1).
    Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default);
    Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default);

    // RV5, RV7
    Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // MA5, MA6
    Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // Den reservation, der er aktiv eller afhentet, eller null. Indekset sikrer, at der højst er én (MS9).
    Task<Reservation?> GetCurrentForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // RV14, RV15
    Task<Reservation?> GetActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    // RV8
    Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default);
}
