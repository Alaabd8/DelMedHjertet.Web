using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Shared;

namespace DelMedHjertet.Domain.Reservations;

public class Reservation : EntityBase
{
    public int ListingId { get; private set; }
    public int ReservedById { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public ReservationStatus Status { get; private set; }

    private Reservation() { } // EF Core

    // Den eneste måde at oprette en reservation på. Reglerne tjekkes her, så de også gælder, hvis nogen
    // kalder API'et direkte (RV3, RV4). "Allerede reserveret" (RV5) kan kun afgøres af databasen.
    public static Reservation Create(Listing listing, int reservedById, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(listing);
        if (listing.Id <= 0)
            throw new ArgumentException("Annoncen findes ikke.", nameof(listing));
        if (reservedById <= 0)
            throw new ArgumentException("Ugyldig bruger.", nameof(reservedById));
        if (listing.Type != ListingType.Offer)
            throw new ArgumentException("Kun annoncer kan reserveres.", nameof(listing));
        if (listing.Status != ListingStatus.Active)
            throw new ArgumentException("Annoncen er ikke aktiv.", nameof(listing));
        if (listing.OwnerId == reservedById)
            throw new ArgumentException("Du kan ikke reservere din egen annonce.", nameof(reservedById));
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Tidspunktet skal være i UTC.", nameof(nowUtc));

        return new Reservation
        {
            ListingId = listing.Id,
            ReservedById = reservedById,
            CreatedAtUtc = nowUtc,
            Status = ReservationStatus.Active
        };
    }
}
