using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class EditListingTests
{
    private static readonly DateTime Created = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
    private const string OwnerIdentity = "identity-ejer";
    private const string StrangerIdentity = "identity-fremmed";

    private readonly Listing sofa =
        new(7, ListingType.Offer, "Sofa", "Grå", ListingCategory.Furniture, "Odense", Created) { Id = 42 };

    private readonly FakeUsers users = new(
        new User(OwnerIdentity, "Ejer") { Id = 7 },
        new User(StrangerIdentity, "Fremmed") { Id = 9 });

    private FakeListings listings = null!;

    private static EditListingCommand ValidCommand() => new()
    {
        Title = "Lænestol",
        Description = "Brun",
        Category = ListingCategory.Other,
        City = "Vejle"
    };

    private EditListingCommandHandler Handler(Reservation? current = null, params Listing[] stored)
    {
        listings = new FakeListings(stored.Length > 0 ? stored : [sofa]);
        return new EditListingCommandHandler(users, listings, new FakeReservations(current));
    }

    [Fact]
    public async Task OwnerEditsListing() // RS4, RS6
    {
        var result = await Handler().HandleAsync(OwnerIdentity, 42, ValidCommand());

        Assert.True(result.Succeeded);
        Assert.Equal("Lænestol", sofa.Title);
        Assert.Equal("Brun", sofa.Description);
        Assert.Equal(ListingCategory.Other, sofa.Category);
        Assert.Equal("Vejle", sofa.City);
        Assert.Equal(Created, sofa.CreatedAtUtc); // springer ikke op øverst i listen
        Assert.Same(sofa, Assert.Single(listings.Updated));
    }

    [Fact]
    public async Task OwnerCanAlsoEditARequest() // beslutning 1
    {
        var wanted = new Listing(7, ListingType.Wanted, "Cykel", "", ListingCategory.Other, "Odense", Created)
            { Id = 43 };

        var result = await Handler(null, wanted).HandleAsync(OwnerIdentity, 43, ValidCommand());

        Assert.True(result.Succeeded);
        Assert.Equal(ListingType.Wanted, wanted.Type);
    }

    [Fact]
    public async Task StrangerGetsNotFoundAndNothingChanges() // RS2
    {
        var result = await Handler().HandleAsync(StrangerIdentity, 42, ValidCommand());

        Assert.Equal(EditListingResult.NotFound, result);
        Assert.Equal("Sofa", sofa.Title);
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task StrangerCannotSeeWhetherListingExists() => // RS2
        Assert.Equal(await Handler().HandleAsync(StrangerIdentity, 42, ValidCommand()),
            await Handler().HandleAsync(StrangerIdentity, 999, ValidCommand()));

    [Fact]
    public async Task StrangerWithInvalidValuesStillGetsNotFound() // RS2: ejerskab tjekkes før validering
    {
        var command = ValidCommand();
        command.Title = "";

        Assert.Equal(EditListingResult.NotFound, await Handler().HandleAsync(StrangerIdentity, 42, command));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task UnknownIdIsNotFound(int listingId) => // RS14
        Assert.Equal(EditListingResult.NotFound, await Handler().HandleAsync(OwnerIdentity, listingId, ValidCommand()));

    [Theory]
    [InlineData("")]
    [InlineData("identity-findes-ikke")]
    public async Task MissingOrUnknownUserIsNotFound(string identityUserId) => // RS1
        Assert.Equal(EditListingResult.NotFound, await Handler().HandleAsync(identityUserId, 42, ValidCommand()));

    [Fact]
    public async Task ListingRemovedByAdminIsNotFound() // RS9
    {
        var handler = Handler();
        sofa.Remove();

        Assert.Equal(EditListingResult.NotFound, await handler.HandleAsync(OwnerIdentity, 42, ValidCommand()));
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task InvalidValuesGiveAllErrorsAndNothingChanges() // RS4
    {
        var command = new EditListingCommand { Title = "ab", Category = (ListingCategory)99, City = "A" };

        var result = await Handler().HandleAsync(OwnerIdentity, 42, command);

        Assert.Equal(EditListingOutcome.Invalid, result.Outcome);
        Assert.Equal(3, result.Errors.Length); // titel, kategori og by
        Assert.Equal("Sofa", sofa.Title);
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task ReservedListingIsLocked() // RS5
    {
        var result = await Handler(Reservation.Create(sofa, 9, Created)).HandleAsync(OwnerIdentity, 42, ValidCommand());

        Assert.Equal(EditListingResult.Locked, result);
        Assert.Equal("Sofa", sofa.Title);
        Assert.Empty(listings.Updated);
    }

    [Fact]
    public async Task GivenAwayListingIsLocked() // RS5
    {
        var pickedUp = Reservation.Create(sofa, 9, Created);
        pickedUp.MarkPickedUp(7, 7, Created);

        var result = await Handler(pickedUp).HandleAsync(OwnerIdentity, 42, ValidCommand());

        Assert.Equal(EditListingResult.Locked, result);
        Assert.Empty(listings.Updated);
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

    // current er den aktive eller afhentede reservation på opslaget, eller null.
    private class FakeReservations(Reservation? current) : IReservationRepository
    {
        public Task<Reservation?> GetCurrentForListingAsync(int listingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(current is not null && current.ListingId == listingId ? current : null);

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
