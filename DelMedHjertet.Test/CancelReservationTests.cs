using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class CancelReservationTests
{
    private static readonly DateTime Created = new(2026, 9, 30, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTimeOffset Now = new(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);
    private const string OwnerIdentity = "identity-ejer";
    private const string ReserverIdentity = "identity-alaa";
    private const string StrangerIdentity = "identity-fremmed";

    private static readonly Listing Sofa =
        new(7, ListingType.Offer, "Sofa", "", ListingCategory.Furniture, "Odense", Created) { Id = 42 };

    private readonly FakeUsers users = new(
        new User(OwnerIdentity, "Ejer") { Id = 7 },
        new User(ReserverIdentity, "Alaa") { Id = 8 },
        new User(StrangerIdentity, "Fremmed") { Id = 9 });

    private readonly Reservation active = Reservation.Create(Sofa, 8, Created);
    private FakeReservations reservations = null!;

    private CancelReservationCommandHandler Handler(Reservation? current)
    {
        reservations = new FakeReservations(current);
        return new CancelReservationCommandHandler(users, new FakeListings(Sofa), reservations, new FixedTime(Now));
    }

    [Fact]
    public async Task ReserverCanCancel() // AR2
    {
        var result = await Handler(active).HandleAsync(ReserverIdentity, 42);

        Assert.Equal(CancelReservationOutcome.Cancelled, result.Outcome);
        Assert.Equal(CancelledBy.Reserver, result.CancelledBy);
        var saved = Assert.Single(reservations.Updated);
        Assert.Equal(ReservationStatus.Cancelled, saved.Status);
        Assert.Equal(Now.UtcDateTime, saved.CancelledAtUtc); // serverens tid
    }

    [Fact]
    public async Task OwnerCanCancel() // AR3
    {
        var result = await Handler(active).HandleAsync(OwnerIdentity, 42);

        Assert.Equal(CancelReservationOutcome.Cancelled, result.Outcome);
        Assert.Equal(CancelledBy.Owner, result.CancelledBy);
        Assert.Single(reservations.Updated);
    }

    [Theory]
    [InlineData(StrangerIdentity)] // AR4
    [InlineData("ukendt-bruger")]
    [InlineData("")]
    public async Task EveryoneElseGetsNotFoundAndNothingIsSaved(string identityUserId)
    {
        var result = await Handler(active).HandleAsync(identityUserId, 42);

        Assert.Equal(CancelReservationOutcome.NotFound, result.Outcome);
        Assert.Empty(reservations.Updated);
        Assert.Equal(ReservationStatus.Active, active.Status);
    }

    [Fact]
    public async Task NoActiveReservationGivesTheSameNotFound() // AR8, og samme svar som AR4
    {
        var noReservation = await Handler(current: null).HandleAsync(OwnerIdentity, 42);
        var stranger = await Handler(active).HandleAsync(StrangerIdentity, 42);

        Assert.Equal(stranger, noReservation); // en fremmed kan ikke se forskel
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task UnknownListingGivesNotFound(int listingId)
    {
        var result = await Handler(active).HandleAsync(ReserverIdentity, listingId);

        Assert.Equal(CancelReservationOutcome.NotFound, result.Outcome);
        Assert.Empty(reservations.Updated);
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

    [Fact]
    public async Task OtherPartyCancelledAtTheSameTimeGivesNotFound() // X1
    {
        // Begge læser reservationen som aktiv. Den anden part gemmer først, så databasen afviser denne gemning.
        var handler = Handler(active);
        reservations.ThrowChangedOnUpdate = true;

        var result = await handler.HandleAsync(OwnerIdentity, 42);

        Assert.Equal(CancelReservationResult.NotFound, result);
    }

    private class FakeReservations(Reservation? current) : IReservationRepository
    {
        public bool ThrowChangedOnUpdate { get; set; }
        public List<Reservation> Updated { get; } = [];

        public Task<Reservation?> GetActiveForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(current is not null && current.ListingId == listingId ? current : null);

        public Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default)
        {
            if (ThrowChangedOnUpdate)
                throw new ReservationChangedException(new Exception("0 rækker opdateret"));
            Updated.Add(reservation);
            return Task.CompletedTask;
        }

        public Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<Reservation?> GetCurrentForListingAsync(int listingId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
