using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class GetReservationTests
{
    private static readonly DateTime Now = new(2026, 9, 30, 10, 0, 0, DateTimeKind.Utc);
    private const string OwnerIdentity = "identity-ejer";
    private const string ReserverIdentity = "identity-alaa";
    private const string StrangerIdentity = "identity-fremmed";

    private static readonly Listing Sofa =
        new(7, ListingType.Offer, "Sofa", "", ListingCategory.Furniture, "Odense", Now) { Id = 42 };

    private readonly FakeUsers users = new(
        new User(OwnerIdentity, "Ejer") { Id = 7 },
        new User(ReserverIdentity, "Alaa") { Id = 8 },
        new User(StrangerIdentity, "Fremmed") { Id = 9 });

    private GetReservationQueryHandler Handler(Reservation? active) =>
        new(users, new FakeListings(Sofa), new FakeReservations(active));

    private static Reservation ReservedByAlaa() => Reservation.Create(Sofa, 8, Now);

    [Fact]
    public async Task OwnerSeesWhoReserved() // RV15
    {
        var details = await Handler(ReservedByAlaa()).HandleAsync(OwnerIdentity, 42);

        Assert.NotNull(details);
        Assert.Equal("Alaa", details.ReservedByName);
        Assert.Equal(Now, details.CreatedAtUtc);
        Assert.False(details.IsMine);
        Assert.True(details.IsOwner); // AR12: ejeren får knappen "Frigiv annoncen"
    }

    [Fact]
    public async Task ReserverSeesOwnReservation()
    {
        var details = await Handler(ReservedByAlaa()).HandleAsync(ReserverIdentity, 42);

        Assert.NotNull(details);
        Assert.True(details.IsMine);
        Assert.False(details.IsOwner);
    }

    [Theory]
    [InlineData(StrangerIdentity)] // RV16: en anden bruger
    [InlineData("ukendt-bruger")]
    [InlineData("")]
    public async Task EveryoneElseGetsNothing(string identityUserId) =>
        Assert.Null(await Handler(ReservedByAlaa()).HandleAsync(identityUserId, 42));

    [Fact]
    public async Task NoReservationGivesNothing() =>
        Assert.Null(await Handler(active: null).HandleAsync(OwnerIdentity, 42));

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task UnknownListingGivesNothing(int listingId) =>
        Assert.Null(await Handler(ReservedByAlaa()).HandleAsync(OwnerIdentity, listingId));

    [Fact]
    public void DetailsContainOnlyNameTimeAndIsMine()
    {
        // RV17: ingen e-mail og ingen bruger-id.
        var names = typeof(ReservationDetails).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "CreatedAtUtc", "IsMine", "IsOwner", "ReservedByName" }, names);
    }

    private class FakeUsers(params User[] stored) : IUserRepository
    {
        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(user => user.IdentityUserId == identityUserId));

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(user => user.Id == id));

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

    private class FakeReservations(Reservation? active) : IReservationRepository
    {
        public Task<Reservation?> GetActiveForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(active is not null && active.ListingId == listingId ? active : null);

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
        public Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
