using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Shared;

namespace DelMedHjertet.Domain.Reservations;

public class Reservation : EntityBase
{
    public int ListingId { get; private set; }
    public int ReservedById { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; } // tom, så længe reservationen er aktiv
    public CancelledBy? CancelledBy { get; private set; }
    public DateTime? PickedUpAtUtc { get; private set; } // tom, indtil ejeren markerer tingen som hentet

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

    // Kun den, der reserverede, og ejeren af annoncen må annullere (AR2, AR3, AR4). Reservationen slettes ikke, den
    // får status Cancelled med tid og rolle, så historikken bevares (AR6).
    public void Cancel(int userId, int listingOwnerId, DateTime nowUtc)
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException("Reservationen er ikke aktiv.");
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Tidspunktet skal være i UTC.", nameof(nowUtc));

        CancelledBy = userId == ReservedById ? Reservations.CancelledBy.Reserver
            : userId == listingOwnerId ? Reservations.CancelledBy.Owner
            : throw new ArgumentException("Du kan ikke annullere denne reservation.", nameof(userId));

        Status = ReservationStatus.Cancelled;
        CancelledAtUtc = nowUtc;
    }

    // Når admin fjerner opslaget, annulleres en aktiv reservation (AD7). Ingen bruger-id her: om kalderen er admin,
    // afgøres i Application (AD4), fordi roller ikke hører til domænet.
    public void CancelByAdmin(DateTime nowUtc)
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException("Reservationen er ikke aktiv.");
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Tidspunktet skal være i UTC.", nameof(nowUtc));

        CancelledBy = Reservations.CancelledBy.Admin;
        Status = ReservationStatus.Cancelled;
        CancelledAtUtc = nowUtc;
    }

    // Kun ejeren må markere en aktiv reservation som hentet (MA2, MA3). Kan ikke fortrydes (beslutning 3), og en
    // afhentet reservation kan ikke annulleres, fordi Cancel kun virker på aktive (MA7).
    public void MarkPickedUp(int userId, int listingOwnerId, DateTime nowUtc)
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException("Reservationen er ikke aktiv.");
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Tidspunktet skal være i UTC.", nameof(nowUtc));
        if (userId != listingOwnerId)
            throw new ArgumentException("Kun ejeren kan markere tingen som hentet.", nameof(userId));

        Status = ReservationStatus.PickedUp;
        PickedUpAtUtc = nowUtc;
    }
}
