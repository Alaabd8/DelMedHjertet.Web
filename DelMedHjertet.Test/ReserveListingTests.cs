using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class ReserveListingTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 29, 10, 0, 0, TimeSpan.Zero);
    private const string OwnerIdentity = "identity-ejer";
    private const string ReserverIdentity = "identity-alaa";

    private readonly FakeUsers users = new(
        new User(OwnerIdentity, "Ejer") { Id = 7 },
        new User(ReserverIdentity, "Alaa") { Id = 8 });

    private readonly FakeListings listings = new(
        new Listing(7, ListingType.Offer, "Sofa", "", ListingCategory.Furniture, "Odense", Now.UtcDateTime) { Id = 42 },
        new Listing(7, ListingType.Wanted, "Søger barnevogn", "", ListingCategory.Other, "Odense", Now.UtcDateTime)
            { Id = 43 });

    private readonly FakeReservations reservations = new();

    private ReserveListingCommandHandler Handler() => new(users, listings, reservations, new FixedTime(Now));

    [Fact]
    public async Task ReservesWithUserFromLoginAndServerTime()
    {
        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingOutcome.Reserved, result.Outcome);
        var saved = Assert.Single(reservations.Saved);
        Assert.Equal(42, saved.ListingId);
        Assert.Equal(8, saved.ReservedById); // RV2
        Assert.Equal(Now.UtcDateTime, saved.CreatedAtUtc);
        Assert.Equal(FakeReservations.NewId, result.ReservationId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task UnknownListingIsNotFound(int listingId) // RV10
    {
        var result = await Handler().HandleAsync(ReserverIdentity, listingId);

        Assert.Equal(ReserveListingOutcome.NotFound, result.Outcome);
        Assert.Empty(reservations.Saved);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ukendt-bruger")]
    public async Task UserWithoutProfileIsNotAllowed(string identityUserId)
    {
        var result = await Handler().HandleAsync(identityUserId, 42);

        Assert.Equal(ReserveListingOutcome.NotAllowed, result.Outcome);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task CannotReserveOwnListing() // RV4
    {
        var result = await Handler().HandleAsync(OwnerIdentity, 42);

        Assert.Equal(ReserveListingOutcome.NotAllowed, result.Outcome);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task CannotReserveARequest() // RV3
    {
        var result = await Handler().HandleAsync(ReserverIdentity, 43);

        Assert.Equal(ReserveListingOutcome.NotAllowed, result.Outcome);
        Assert.Empty(reservations.Saved);
    }

    // En reservation af annonce 42, lavet af brugeren med det givne id.
    private Reservation ActiveBy(int userId)
    {
        var reservation = Reservation.Create(listings.Stored[0], userId, Now.UtcDateTime);
        reservation.Id = 99;
        return reservation;
    }

    [Fact]
    public async Task ListingReservedBySomeoneElseGivesAlreadyReserved() // RV5
    {
        reservations.Active = ActiveBy(userId: 9);

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingOutcome.AlreadyReserved, result.Outcome);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task GivenAwayListingCannotBeReserved() // MA6
    {
        reservations.PickedUp = true;

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingResult.GivenAway, result);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task DatabaseConflictAfterPickUpSaysGivenAway() // MA6: indekset afviste, fordi annoncen blev givet væk
    {
        reservations.ThrowConflictOnAdd = true;
        reservations.ActiveAfterConflict = null;
        reservations.PickedUpAfterConflict = true;

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingResult.GivenAway, result);
    }

    [Fact]
    public async Task ReservingOwnReservationAgainIsASuccessWithoutSavingAgain() // RV14 (W2, dobbeltklik)
    {
        reservations.Active = ActiveBy(userId: 8);

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingOutcome.Reserved, result.Outcome);
        Assert.Equal(99, result.ReservationId);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task DatabaseConflictWithOwnDoubleClickIsASuccess() // RV6 + RV14
    {
        // To klik fra samme bruger når begge forbi tjekket. Databasen afviser det andet, og vinderen er brugeren selv.
        reservations.ThrowConflictOnAdd = true;
        reservations.ActiveAfterConflict = ActiveBy(userId: 8);

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingOutcome.Reserved, result.Outcome);
    }

    [Theory]
    [InlineData(2, ReserveListingOutcome.Reserved)]
    [InlineData(3, ReserveListingOutcome.NotAllowed)]
    public async Task UserCanHaveAtMostThreeActiveReservations(int active, ReserveListingOutcome expected) // RV8
    {
        reservations.ActiveByUser = active;

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(expected, result.Outcome);
    }

    [Fact]
    public async Task DatabaseConflictGivesAlreadyReserved() // RV6
    {
        // Tjekket siger "ledig", men en anden når at gemme først. Databasen afviser, og handleren svarer pænt.
        reservations.ThrowConflictOnAdd = true;
        reservations.ActiveAfterConflict = ActiveBy(userId: 9);

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingOutcome.AlreadyReserved, result.Outcome);
    }

    [Fact]
    public async Task ListingDeletedAtTheSameTimeGivesNotFound() // K2
    {
        // Tjekket fandt opslaget, men ejeren slettede det, før reservationen blev gemt. Fremmednøglen afviser.
        reservations.ThrowDeletedOnAdd = true;

        var result = await Handler().HandleAsync(ReserverIdentity, 42);

        Assert.Equal(ReserveListingResult.NotFound, result);
        Assert.Empty(reservations.Saved);
    }

    private class FakeUsers(params User[] stored) : IUserRepository
    {
        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(user => user.IdentityUserId == identityUserId));

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FakeListings(params Listing[] stored) : IListingRepository
    {
        public Listing[] Stored => stored;

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(listing => listing.Id == id));

        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FakeReservations : IReservationRepository
    {
        public const int NewId = 5;
        public Reservation? Active { get; set; }
        public Reservation? ActiveAfterConflict { get; set; }
        public int ActiveByUser { get; set; }
        public bool ThrowConflictOnAdd { get; set; }
        public bool ThrowDeletedOnAdd { get; set; }
        public List<Reservation> Saved { get; } = [];
        private bool conflictHappened;

        public Task<Reservation?> GetActiveForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(conflictHappened ? ActiveAfterConflict : Active);

        public Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public bool PickedUp { get; set; }
        public bool PickedUpAfterConflict { get; set; }
        public Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(conflictHappened ? PickedUpAfterConflict : PickedUp);

        public Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ActiveByUser);

        public Task<Reservation?> GetCurrentForListingAsync(int listingId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
        {
            if (ThrowConflictOnAdd)
            {
                conflictHappened = true;
                throw new ListingAlreadyReservedException(new Exception("unik-fejl fra databasen"));
            }
            if (ThrowDeletedOnAdd)
                throw new ListingDeletedException(new Exception("fremmednøglefejl fra databasen"));
            reservation.Id = NewId; // som databasen ville gøre
            Saved.Add(reservation);
            return Task.CompletedTask;
        }

        public Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
