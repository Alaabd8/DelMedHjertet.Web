using DelMedHjertet.Application.ListingApp;
using DelMedHjertet.Domain.Entities;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Database;

public sealed class ListingRepository(DelMedHjertetDbContext db) : IListingRepository
{
    public async Task AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ListingSummary>> ListOpenAsync(ListingCategory? category,
        DateOnly today, CancellationToken cancellationToken = default)
    {
        var query = db.Listings.AsNoTracking().Where(listing => listing.PickupDeadline >= today);
        if (category is not null)
            query = query.Where(listing => listing.Category == category);

        return await query
            .OrderByDescending(listing => listing.Id)
            .Join(db.UserProfiles, listing => listing.OwnerId, user => user.Id,
                (listing, user) => new ListingSummary(listing.Id, listing.Title, listing.Category,
                    listing.Description, listing.City, listing.PickupDeadline, user.Name))
            .ToListAsync(cancellationToken);
    }
}
