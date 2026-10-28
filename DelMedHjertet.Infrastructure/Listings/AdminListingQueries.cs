using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Listings;

// Alle opslag med ejerens navn og status i én forespørgsel, så der ikke laves ét opslag pr. række (AD6).
public class AdminListingQueries(DelMedHjertetDbContext db) : IAdminListingQueries
{
    public async Task<IReadOnlyList<AdminListingSummary>> GetListingPageAsync(int skip, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await db.Listings
            .AsNoTracking()
            .Join(db.UserProfiles, listing => listing.OwnerId, owner => owner.Id,
                (listing, owner) => new
                {
                    listing.Id,
                    listing.Type,
                    listing.Title,
                    listing.City,
                    listing.CreatedAtUtc,
                    listing.Status,
                    OwnerName = owner.Name,
                    // Højst én reservation er aktiv eller afhentet (det filtrerede indeks).
                    Current = db.Reservations
                        .Where(reservation => reservation.ListingId == listing.Id
                            && (reservation.Status == ReservationStatus.Active
                                || reservation.Status == ReservationStatus.PickedUp))
                        .Select(reservation => (ReservationStatus?)reservation.Status)
                        .FirstOrDefault()
                })
            .OrderByDescending(row => row.CreatedAtUtc)
            .ThenByDescending(row => row.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return rows.Select(row => new AdminListingSummary(row.Id, row.Type, row.Title, row.City, row.CreatedAtUtc,
            row.OwnerName, StatusOf(row.Status, row.Current))).ToList();
    }

    // Fjernet vinder over alt andet. Derefter afhentet, reserveret og til sidst ledig.
    private static AdminListingStatus StatusOf(ListingStatus listing, ReservationStatus? current) =>
        listing == ListingStatus.Removed ? AdminListingStatus.Removed
        : current == ReservationStatus.PickedUp ? AdminListingStatus.GivenAway
        : current == ReservationStatus.Active ? AdminListingStatus.Reserved
        : AdminListingStatus.Available;
}
