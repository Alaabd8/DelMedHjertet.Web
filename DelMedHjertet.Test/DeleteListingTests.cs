using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class DeleteListingTests
{
    private static readonly DateTime Created = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
    private const string OwnerIdentity = "identity-ejer";
    private const string StrangerIdentity = "identity-fremmed";

    private readonly Listing sofa =
        new(7, ListingType.Offer, "Sofa", "", ListingCategory.Furniture, "Odense", Created) { Id = 42 };

    private readonly FakeUsers users = new(
        new User(OwnerIdentity, "Ejer") { Id = 7 },
        new User(StrangerIdentity, "Fremmed") { Id = 9 });

    private FakeListings listings = null!;

    private DeleteListingCommandHandler Handler(params Listing[] stored)
    {
        listings = new FakeListings(stored.Length > 0 ? stored : [sofa]);
        return new DeleteListingCommandHandler(users, listings);
    }

    [Fact]
    public async Task OwnerDeletesListing() // RS7
    {
        var result = await Handler().HandleAsync(OwnerIdentity, 42);

        Assert.Equal(DeleteListingResult.Deleted, result);
        Assert.Same(sofa, Assert.Single(listings.Deleted));
    }

    [Fact]
    public async Task OwnerCanAlsoDeleteARequest() // beslutning 1
    {
        var wanted = new Listing(7, ListingType.Wanted, "Cykel", "", ListingCategory.Other, "Odense", Created)
            { Id = 43 };

        Assert.Equal(DeleteListingResult.Deleted, await Handler(wanted).HandleAsync(OwnerIdentity, 43));
    }

    [Fact]
    public async Task StrangerGetsNotFoundAndNothingIsDeleted() // RS2
    {
        var result = await Handler().HandleAsync(StrangerIdentity, 42);

        Assert.Equal(DeleteListingResult.NotFound, result);
        Assert.Empty(listings.Deleted);
    }

    [Fact]
    public async Task StrangerCannotSeeWhetherListingExists() => // RS2
        Assert.Equal(await Handler().HandleAsync(StrangerIdentity, 42),
            await Handler().HandleAsync(StrangerIdentity, 999));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task UnknownIdIsNotFound(int listingId) => // RS14
        Assert.Equal(DeleteListingResult.NotFound, await Handler().HandleAsync(OwnerIdentity, listingId));

    [Theory]
    [InlineData("")]
    [InlineData("identity-findes-ikke")]
    public async Task MissingOrUnknownUserIsNotFound(string identityUserId) => // RS1
        Assert.Equal(DeleteListingResult.NotFound, await Handler().HandleAsync(identityUserId, 42));

    [Fact]
    public async Task ListingRemovedByAdminCannotBeDeleted() // RS9: ejeren kan ikke skjule sporet af admins indgriben
    {
        var handler = Handler();
        sofa.Remove();

        Assert.Equal(DeleteListingResult.NotFound, await handler.HandleAsync(OwnerIdentity, 42));
        Assert.Empty(listings.Deleted);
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
        public List<Listing> Deleted { get; } = [];

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(listing => listing.Id == id));

        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default)
        {
            Deleted.Add(listing);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
