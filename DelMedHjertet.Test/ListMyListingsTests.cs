using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class ListMyListingsTests
{
    private static readonly DateTime Now = new(2026, 9, 30, 10, 0, 0, DateTimeKind.Utc);
    private const string OwnerIdentity = "identity-ejer";

    private static readonly User Owner = new(OwnerIdentity, "Ejer") { Id = 7 };
    private static readonly User Bente = new("identity-bente", "Bente") { Id = 8 };

    private static Listing Offer(int id, string title) =>
        new(7, ListingType.Offer, title, "", ListingCategory.Other, "Odense", Now) { Id = id };

    private readonly Listing ledig = Offer(1, "Ledig ting");
    private readonly Listing reserveret = Offer(2, "Reserveret ting");
    private readonly Listing givet = Offer(3, "Givet ting");
    private readonly Listing forespoergsel =
        new(7, ListingType.Wanted, "Søger cykel", "", ListingCategory.Other, "Odense", Now) { Id = 4 };

    private FakeListings listingsFake = null!;

    private ListMyListingsQueryHandler Handler()
    {
        var reserved = Reservation.Create(reserveret, Bente.Id, Now);
        var pickedUp = Reservation.Create(givet, Bente.Id, Now);
        pickedUp.MarkPickedUp(Owner.Id, Owner.Id, Now);

        listingsFake = new FakeListings(ledig, reserveret, givet, forespoergsel);
        return new ListMyListingsQueryHandler(
            new FakeUsers(Owner, Bente),
            listingsFake,
            new FakeReservations(new Dictionary<int, Reservation> { [2] = reserved, [3] = pickedUp }));
    }

    [Fact]
    public async Task ShowsStatusAndWhoReservedOrGotIt() // MS9, løser Y2
    {
        var mine = await Handler().HandleAsync(OwnerIdentity);

        Assert.NotNull(mine);
        Assert.Equal((MyListingStatus.Available, (string?)null), Find(mine, 1));
        Assert.Equal((MyListingStatus.Reserved, "Bente"), Find(mine, 2));
        Assert.Equal((MyListingStatus.GivenAway, "Bente"), Find(mine, 3));
        Assert.Equal((MyListingStatus.Available, (string?)null), Find(mine, 4)); // en forespørgsel
    }

    [Fact]
    public async Task RemovedByAdminIsShownAsRemoved() // AD7
    {
        var handler = Handler();
        reserveret.Remove(); // har en aktiv reservation, men fjernet vinder

        var mine = await handler.HandleAsync(OwnerIdentity);

        Assert.Equal((MyListingStatus.Removed, (string?)null), Find(mine!, 2));
        Assert.Equal((MyListingStatus.Available, (string?)null), Find(mine!, 1)); // de andre er uændrede
    }

    [Fact]
    public async Task AsksOnlyForTheLoggedInUsersListingsAndAtMost50() // MS10, beslutning 5
    {
        await Handler().HandleAsync(OwnerIdentity);

        Assert.Equal(Owner.Id, listingsFake.AskedOwnerId);
        Assert.Equal(50, listingsFake.AskedTake);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ukendt-bruger")]
    public async Task UnknownUserGetsNothing(string identityUserId) =>
        Assert.Null(await Handler().HandleAsync(identityUserId));

    [Fact]
    public void SummaryHasNoOwnerIdOrEmail()
    {
        var names = typeof(MyListingSummary).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            new[] { "City", "CounterpartName", "CreatedAtUtc", "Id", "Status", "Title", "Type" },
            names);
    }

    private static (MyListingStatus, string?) Find(IReadOnlyList<MyListingSummary> mine, int id)
    {
        var item = mine.Single(listing => listing.Id == id);
        return (item.Status, item.CounterpartName);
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
        public int? AskedOwnerId { get; private set; }
        public int? AskedTake { get; private set; }

        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default)
        {
            AskedOwnerId = ownerId;
            AskedTake = take;
            return Task.FromResult<IReadOnlyList<Listing>>(
                stored.Where(listing => listing.OwnerId == ownerId).Take(take).ToList());
        }

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FakeReservations(Dictionary<int, Reservation> current) : IReservationRepository
    {
        public Task<Reservation?> GetCurrentForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(current.GetValueOrDefault(listingId));

        public Task<Reservation?> GetActiveForListingAsync(int listingId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> HasActiveForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<bool> HasPickedUpForListingAsync(int listingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<int> CountActiveByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Reservation reservation, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
