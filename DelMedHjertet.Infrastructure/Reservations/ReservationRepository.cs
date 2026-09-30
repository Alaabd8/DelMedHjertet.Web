using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Reservations;

public class ReservationRepository(DelMedHjertetDbContext db) : IReservationRepository
{
    public Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Reservations.FirstOrDefaultAsync(reservation => reservation.Id == id, cancellationToken);

    public async Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        db.Reservations.Add(reservation);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Det unikke indeks afviste en aktiv reservation nummer to (RV6). Samme teknik som ved dublet-e-mail.
            db.Entry(reservation).State = EntityState.Detached;
            throw new ListingAlreadyReservedException(exception);
        }
    }

    public async Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        db.Reservations.Update(reservation);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Ingen række matchede den gamle status: en anden har ændret reservationen i mellemtiden (X1).
            db.Entry(reservation).State = EntityState.Detached;
            throw new ReservationChangedException(exception);
        }
    }

    public async Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        db.Reservations.Remove(reservation);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
        db.Reservations.AnyAsync(reservation =>
            reservation.ListingId == listingId && reservation.Status == ReservationStatus.Active, cancellationToken);

    public Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
        db.Reservations.AnyAsync(reservation =>
            reservation.ListingId == listingId && reservation.Status == ReservationStatus.PickedUp, cancellationToken);

    // Aktiv eller afhentet. Det filtrerede unikke indeks sikrer, at der højst er én (MS9). AsNoTracking: kun læsning.
    public Task<Reservation?> GetCurrentForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
        db.Reservations
            .AsNoTracking()
            .FirstOrDefaultAsync(reservation =>
                reservation.ListingId == listingId
                && (reservation.Status == ReservationStatus.Active
                    || reservation.Status == ReservationStatus.PickedUp), cancellationToken);

    public Task<Reservation?> GetActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
        db.Reservations.FirstOrDefaultAsync(reservation =>
            reservation.ListingId == listingId && reservation.Status == ReservationStatus.Active, cancellationToken);

    public Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Reservations.CountAsync(reservation =>
            reservation.ReservedById == userId && reservation.Status == ReservationStatus.Active, cancellationToken);
}
