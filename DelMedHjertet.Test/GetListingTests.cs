using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class GetListingTests
{
    private static readonly DateTime Now = new(2026, 9, 28, 10, 0, 0, DateTimeKind.Utc);

    private readonly FakeUsers users = new(new User("identity-alaa", "Alaa") { Id = 7 });
    private readonly FakeListings listings = new(
        new Listing(7, ListingType.Offer, "Sofa", "Grå sofa", ListingCategory.Furniture, "Odense", Now) { Id = 42 });

    private GetListingQueryHandler Handler(bool reserved = false, bool givenAway = false) =>
        new(listings, users, new FakeReservations(reserved, givenAway));

    [Fact]
    public async Task ReturnsDetailsWithOwnerName()
    {
        var details = await Handler().HandleAsync(42);

        Assert.NotNull(details);
        Assert.Equal(42, details.Id);
        Assert.Equal(ListingType.Offer, details.Type); // F5
        Assert.Equal("Sofa", details.Title);
        Assert.Equal("Grå sofa", details.Description);
        Assert.Equal(ListingCategory.Furniture, details.Category);
        Assert.Equal("Odense", details.City);
        Assert.Equal(Now, details.CreatedAtUtc);
        Assert.Equal("Alaa", details.OwnerName);
    }

    [Fact]
    public async Task UnknownIdIsNotFound() => Assert.Null(await Handler().HandleAsync(999));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidIdIsNotFoundWithoutAskingTheDatabase(int id)
    {
        Assert.Null(await Handler().HandleAsync(id));
        Assert.False(listings.WasCalled);
    }

    [Fact]
    public async Task ListingWithoutOwnerIsNotFound()
    {
        var handler = new GetListingQueryHandler(listings, new FakeUsers(null), new FakeReservations(false));
        Assert.Null(await handler.HandleAsync(42));
    }

    [Fact]
    public void DetailsContainNoOwnerIdOrEmail()
    {
        // S2: kun disse felter må sendes ud.
        var names = typeof(ListingDetails).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            new[] { "Category", "City", "CreatedAtUtc", "Description", "Id", "IsGivenAway", "IsMine", "IsReserved", "OwnerName", "Title", "Type" },
            names);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowsWhetherTheListingIsReserved(bool reserved)
    {
        // RV7: en reserveret annonce kan stadig ses, men med "Reserveret".
        var details = await Handler(reserved).HandleAsync(42);

        Assert.NotNull(details);
        Assert.Equal(reserved, details.IsReserved);
    }

    [Theory]
    [InlineData("identity-alaa", true)]    // ejeren selv (MS11)
    [InlineData("identity-fremmed", false)]
    [InlineData(null, false)]              // anonym
    [InlineData("", false)]
    public async Task IsMineOnlyForTheOwner(string? viewer, bool expected)
    {
        var details = await Handler().HandleAsync(42, viewer);

        Assert.NotNull(details);
        Assert.Equal(expected, details.IsMine);
    }

    [Fact]
    public async Task ShowsThatTheListingIsGivenAway() // MA5: siden kan stadig ses, med "Givet væk"
    {
        var details = await Handler(givenAway: true).HandleAsync(42);

        Assert.NotNull(details);
        Assert.True(details.IsGivenAway);
        Assert.False(details.IsReserved);
    }

    private class FakeReservations(bool hasActive, bool pickedUp = false) : IReservationRepository
    {
        public Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(hasActive);

        public Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(pickedUp);

        public Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<Reservation?> GetActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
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

    private class FakeListings(Listing listing) : IListingRepository
    {
        public bool WasCalled { get; private set; }

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            return Task.FromResult(id == listing.Id ? listing : null);
        }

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

    private class FakeUsers(User? user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(user is not null && id == user.Id ? user : null);

        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
