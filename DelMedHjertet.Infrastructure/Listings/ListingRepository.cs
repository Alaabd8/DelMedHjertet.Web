using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Listings;

public class ListingRepository(DelMedHjertetDbContext db) : IListingRepository
{
    public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(listing => listing.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
        CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(listing => listing.Type == type && listing.Status == ListingStatus.Active)
            .Where(listing => !db.Reservations.Any(reservation =>
                reservation.ListingId == listing.Id
                && (reservation.Status == ReservationStatus.Active
                    || reservation.Status == ReservationStatus.PickedUp)))
            .OrderByDescending(listing => listing.CreatedAtUtc)
            .ThenByDescending(listing => listing.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
        CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(listing => listing.OwnerId == ownerId)
            .OrderByDescending(listing => listing.CreatedAtUtc)
            .ThenByDescending(listing => listing.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        db.Listings.Update(listing);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        db.Listings.Remove(listing);
        await db.SaveChangesAsync(cancellationToken);
    }
}
