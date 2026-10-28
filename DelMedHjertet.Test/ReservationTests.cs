using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using Xunit;

namespace DelMedHjertet.Test;

public class ReservationTests
{
    private static readonly DateTime Now = new(2026, 9, 29, 10, 0, 0, DateTimeKind.Utc);
    private const int OwnerId = 7;
    private const int OtherUserId = 8;

    private static Listing Listing(ListingType type = ListingType.Offer, int id = 42) =>
        new(OwnerId, type, "Sofa", "", ListingCategory.Furniture, "Odense", Now) { Id = id };

    [Fact]
    public void NewReservationIsActiveWithListingUserAndTime()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Equal(42, reservation.ListingId);
        Assert.Equal(OtherUserId, reservation.ReservedById);
        Assert.Equal(Now, reservation.CreatedAtUtc);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    [Fact]
    public void CannotReserveOwnListing() => // RV4
        Assert.Throws<ArgumentException>(() => Reservation.Create(Listing(), OwnerId, Now));

    [Fact]
    public void CannotReserveARequest() => // RV3
        Assert.Throws<ArgumentException>(() => Reservation.Create(Listing(ListingType.Wanted), OtherUserId, Now));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsInvalidUser(int userId) =>
        Assert.Throws<ArgumentException>(() => Reservation.Create(Listing(), userId, Now));

    [Fact]
    public void RejectsListingThatIsNotSaved() =>
        Assert.Throws<ArgumentException>(() => Reservation.Create(Listing(id: 0), OtherUserId, Now));

    [Fact]
    public void RejectsMissingListing() =>
        Assert.Throws<ArgumentNullException>(() => Reservation.Create(null!, OtherUserId, Now));

    [Fact]
    public void RejectsTimeThatIsNotUtc() =>
        Assert.Throws<ArgumentException>(() =>
            Reservation.Create(Listing(), OtherUserId, new DateTime(2026, 9, 29, 10, 0, 0)));

    private static readonly DateTime Later = Now.AddHours(2);

    [Fact]
    public void NewReservationIsNotCancelled()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Null(reservation.CancelledAtUtc);
        Assert.Null(reservation.CancelledBy);
    }

    [Fact]
    public void ReserverCanCancel() // AR2
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        reservation.Cancel(OtherUserId, OwnerId, Later);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(CancelledBy.Reserver, reservation.CancelledBy);
        Assert.Equal(Later, reservation.CancelledAtUtc);
    }

    [Fact]
    public void OwnerCanCancel() // AR3
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        reservation.Cancel(OwnerId, OwnerId, Later);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(CancelledBy.Owner, reservation.CancelledBy);
    }

    [Fact]
    public void StrangerCannotCancelAndNothingChanges() // AR4
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Throws<ArgumentException>(() => reservation.Cancel(userId: 99, OwnerId, Later));
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Null(reservation.CancelledBy);
    }

    [Fact]
    public void CannotCancelTwice()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);
        reservation.Cancel(OtherUserId, OwnerId, Later);

        Assert.Throws<InvalidOperationException>(() => reservation.Cancel(OwnerId, OwnerId, Later));
        Assert.Equal(CancelledBy.Reserver, reservation.CancelledBy); // den første annullering står stadig
    }

    [Fact]
    public void CancelRejectsTimeThatIsNotUtc()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Throws<ArgumentException>(() =>
            reservation.Cancel(OtherUserId, OwnerId, new DateTime(2026, 9, 30, 12, 0, 0)));
    }

    [Fact]
    public void AdminCancelIsRecordedAsAdmin() // AD7
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        reservation.CancelByAdmin(Later);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(CancelledBy.Admin, reservation.CancelledBy);
        Assert.Equal(Later, reservation.CancelledAtUtc);
    }

    [Fact]
    public void AdminCannotCancelPickedUpOrCancelled()
    {
        var pickedUp = Reservation.Create(Listing(), OtherUserId, Now);
        pickedUp.MarkPickedUp(OwnerId, OwnerId, Later);
        var cancelled = Reservation.Create(Listing(), OtherUserId, Now);
        cancelled.Cancel(OtherUserId, OwnerId, Later);

        Assert.Throws<InvalidOperationException>(() => pickedUp.CancelByAdmin(Later));
        Assert.Throws<InvalidOperationException>(() => cancelled.CancelByAdmin(Later));
        Assert.Equal(ReservationStatus.PickedUp, pickedUp.Status);
        Assert.Equal(CancelledBy.Reserver, cancelled.CancelledBy); // den første annullering står stadig
    }

    [Fact]
    public void AdminCancelRejectsTimeThatIsNotUtc()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Throws<ArgumentException>(() => reservation.CancelByAdmin(new DateTime(2026, 9, 30, 12, 0, 0)));
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    [Fact]
    public void CannotReserveRemovedListing() // AD7
    {
        var listing = Listing();
        listing.Remove();

        Assert.Throws<ArgumentException>(() => Reservation.Create(listing, OtherUserId, Now));
    }

    [Fact]
    public void OwnerCanMarkAsPickedUp() // MA4
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        reservation.MarkPickedUp(OwnerId, OwnerId, Later);

        Assert.Equal(ReservationStatus.PickedUp, reservation.Status);
        Assert.Equal(Later, reservation.PickedUpAtUtc);
        Assert.Null(reservation.CancelledBy);
    }

    [Theory]
    [InlineData(OtherUserId)] // den, der reserverede (MA2)
    [InlineData(99)]          // en fremmed (MA2)
    public void OnlyOwnerCanMarkAsPickedUpAndNothingChanges(int userId)
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Throws<ArgumentException>(() => reservation.MarkPickedUp(userId, OwnerId, Later));
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Null(reservation.PickedUpAtUtc);
    }

    [Fact]
    public void CancelledReservationCannotBePickedUp() // MA3
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);
        reservation.Cancel(OtherUserId, OwnerId, Later);

        Assert.Throws<InvalidOperationException>(() => reservation.MarkPickedUp(OwnerId, OwnerId, Later));
    }

    [Fact]
    public void PickedUpCannotBePickedUpAgainOrCancelled() // MA3, MA7, beslutning 3
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);
        reservation.MarkPickedUp(OwnerId, OwnerId, Later);

        Assert.Throws<InvalidOperationException>(() => reservation.MarkPickedUp(OwnerId, OwnerId, Later));
        Assert.Throws<InvalidOperationException>(() => reservation.Cancel(OtherUserId, OwnerId, Later));
        Assert.Throws<InvalidOperationException>(() => reservation.Cancel(OwnerId, OwnerId, Later));
        Assert.Equal(ReservationStatus.PickedUp, reservation.Status);
    }

    [Fact]
    public void MarkPickedUpRejectsTimeThatIsNotUtc()
    {
        var reservation = Reservation.Create(Listing(), OtherUserId, Now);

        Assert.Throws<ArgumentException>(() =>
            reservation.MarkPickedUp(OwnerId, OwnerId, new DateTime(2026, 9, 30, 12, 0, 0)));
    }

    [Fact]
    public void CanOnlyBeCreatedThroughCreate()
    {
        // Ingen offentlig konstruktør og ingen offentlige settere. Så kan reglerne ikke omgås.
        Assert.Empty(typeof(Reservation).GetConstructors());
        Assert.All(
            new[] { nameof(Reservation.ListingId), nameof(Reservation.ReservedById),
                    nameof(Reservation.CreatedAtUtc), nameof(Reservation.Status),
                    nameof(Reservation.CancelledAtUtc), nameof(Reservation.CancelledBy),
                    nameof(Reservation.PickedUpAtUtc) },
            name => Assert.False(typeof(Reservation).GetProperty(name)!.SetMethod!.IsPublic));
    }
}
