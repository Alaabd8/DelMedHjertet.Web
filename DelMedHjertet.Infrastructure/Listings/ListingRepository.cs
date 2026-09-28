using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Listings;

public class ListingRepository(DelMedHjertetDbContext db) : IListingRepository
{
    public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Listings.FirstOrDefaultAsync(listing => listing.Id == id, cancellationToken);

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
