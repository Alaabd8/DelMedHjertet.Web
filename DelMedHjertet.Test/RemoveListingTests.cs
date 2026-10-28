using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using Xunit;

namespace DelMedHjertet.Test;

public class RemoveListingTests
{
    private static readonly DateTime Created = new(2026, 10, 28, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 12, 0, 0, TimeSpan.Zero);
    private const string AdminIdentity = "identity-admin";
    private const string UserIdentity = "identity-bruger";

    private readonly Listing sofa =
        new(7, ListingType.Offer, "Sofa", "", ListingCategory.Furniture, "Odense", Created) { Id = 42 };

    private FakeListings listings = null!;
    private FakeReservations reservations = null!;

    private RemoveListingCommandHandler Handler(Reservation? active = null)
    {
        listings = new FakeListings(sofa);
        reservations = new FakeReservations(active);
        return new RemoveListingCommandHandler(new FakeRoles(AdminIdentity), listings, reservations,
            new FixedTime(Now));
    }

    [Fact]
    public async Task AdminRemovesListing() // AD7
    {
        var result = await Handler().HandleAsync(AdminIdentity, 42);

        Assert.True(result.Succeeded);
        Assert.False(result.ReservationCancelled);
        Assert.Equal(ListingStatus.Removed, sofa.Status);
        Assert.Same(sofa, Assert.Single(listings.Updated));
    }

    [Theory]
    [InlineData(UserIdentity)]
    [InlineData("")]
    public async Task NonAdminIsForbiddenAndNothingChanges(string identityUserId) // AD3, AD4
    {
        var result = await Handler().HandleAsync(identityUserId, 42);

        Assert.Equal(RemoveListingResult.Forbidden, result);
        Assert.Equal(ListingStatus.Active, sofa.Status);
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task NonAdminCannotSeeWhetherListingExists() // AD4
    {
        // Samme svar for et opslag, der findes, og et, der ikke gør.
        Assert.Equal(await Handler().HandleAsync(UserIdentity, 42), await Handler().HandleAsync(UserIdentity, 999));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task UnknownListingIsNotFound(int listingId) =>
        Assert.Equal(RemoveListingResult.NotFound, await Handler().HandleAsync(AdminIdentity, listingId));

    [Fact]
    public async Task AlreadyRemovedIsNotFound()
    {
        var handler = Handler();
        sofa.Remove();

        Assert.Equal(RemoveListingResult.NotFound, await handler.HandleAsync(AdminIdentity, 42));
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task ActiveReservationIsCancelledByAdmin() // AD7
    {
        var active = Reservation.Create(sofa, 8, Created);

        var result = await Handler(active).HandleAsync(AdminIdentity, 42);

        Assert.True(result.ReservationCancelled);
        Assert.Equal(ReservationStatus.Cancelled, active.Status);
        Assert.Equal(CancelledBy.Admin, active.CancelledBy);
        Assert.Equal(Now.UtcDateTime, active.CancelledAtUtc);
        Assert.Same(active, Assert.Single(reservations.Updated));
    }

    [Fact]
    public async Task ReservationChangedAtTheSameTimeStillRemovesListing() // X1
    {
        var handler = Handler(Reservation.Create(sofa, 8, Created));
        reservations.ThrowChangedOnUpdate = true;

        var result = await handler.HandleAsync(AdminIdentity, 42);

        Assert.True(result.Succeeded);
        Assert.False(result.ReservationCancelled);
        Assert.Equal(ListingStatus.Removed, sofa.Status);
    }

    private class FakeRoles(params string[] admins) : IUserRoles
    {
        public Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(admins.Contains(identityUserId));
    }

    private class FakeListings(params Listing[] stored) : IListingRepository
    {
        public List<Listing> Updated { get; } = [];

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(listing => listing.Id == id));

        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
        {
            Updated.Add(listing);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FakeReservations(Reservation? active) : IReservationRepository
    {
        public bool ThrowChangedOnUpdate { get; set; }
        public List<Reservation> Updated { get; } = [];

        public Task<Reservation?> GetActiveForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(active is not null && active.ListingId == listingId ? active : null);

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
