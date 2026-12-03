using DelMedHjertet.Domain.Reservations;

namespace DelMedHjertet.Application.Reservations;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // Kaster ListingAlreadyReservedException, hvis databasen allerede har en aktiv reservation (RV6), og
    // ListingDeletedException, hvis opslaget blev slettet i samme øjeblik (K2).
    Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default);

    Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default);
    Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default);

    Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default);

    Task<Reservation?> GetCurrentForListingAsync(int listingId, CancellationToken cancellationToken = default);

    Task<Reservation?> GetActiveForListingAsync(int listingId, CancellationToken cancellationToken = default);

    Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default);
}
