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

    // Kun aktive, nyeste først (GV2, GV7). Id som anden sortering, så rækkefølgen er fast ved samme tidspunkt.
    // AsNoTracking: listen læses kun, så EF skal ikke holde styr på ændringer.
    public async Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
        CancellationToken cancellationToken = default) =>
        await db.Listings
            .AsNoTracking()
            .Where(listing => listing.Type == type && listing.Status == ListingStatus.Active)
            // RV7 og MA5: en annonce, der er reserveret eller givet væk, er ikke ledig og vises ikke på listen.
            .Where(listing => !db.Reservations.Any(reservation =>
                reservation.ListingId == listing.Id
                && (reservation.Status == ReservationStatus.Active
                    || reservation.Status == ReservationStatus.PickedUp)))
            .OrderByDescending(listing => listing.CreatedAtUtc)
            .ThenByDescending(listing => listing.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    // Ejerens egne opslag af begge typer, nyeste først (MS9). Bruger det eksisterende indeks på OwnerId.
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
