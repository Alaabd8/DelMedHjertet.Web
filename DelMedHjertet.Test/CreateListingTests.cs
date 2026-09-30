using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class CreateListingTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 28, 10, 0, 0, TimeSpan.Zero);
    private const string AlaaIdentityId = "identity-alaa";

    private readonly FakeUsers users = new(new User(AlaaIdentityId, "Alaa") { Id = 7 });
    private readonly RecordingListings listings = new();

    private CreateListingCommandHandler Handler() => new(users, listings, new FixedTime(Now));

    private static CreateListingCommand ValidCommand() => new()
    {
        Title = "  Sofa ",
        Description = " Grå sofa, god stand ",
        Category = ListingCategory.Furniture,
        City = " Odense "
    };

    [Fact]
    public async Task SavesListingWithOwnerFromLoginAndServerTime()
    {
        var result = await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, ValidCommand());

        Assert.True(result.Succeeded);
        var saved = Assert.Single(listings.Saved);
        Assert.Equal(7, saved.OwnerId);
        Assert.Equal(Now.UtcDateTime, saved.CreatedAtUtc);
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal("Sofa", saved.Title);
        Assert.Equal("Grå sofa, god stand", saved.Description);
        Assert.Equal("Odense", saved.City);
        Assert.Equal(RecordingListings.NewId, result.ListingId);
    }

    [Theory]
    [InlineData(ListingType.Offer)]
    [InlineData(ListingType.Wanted)]
    public async Task SavesTheTypeFromTheCallerNotFromTheCommand(ListingType type)
    {
        var result = await Handler().HandleAsync(AlaaIdentityId, type, ValidCommand());

        Assert.True(result.Succeeded);
        Assert.Equal(type, Assert.Single(listings.Saved).Type);
    }

    [Fact]
    public void CommandHasNoTypeField()
    {
        // F2 og A8: klienten kan kun sende de fire felter. Type, ejer, status og tid findes ikke på kommandoen.
        var names = typeof(CreateListingCommand).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "Category", "City", "Description", "Title" }, names);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ukendt-bruger")]
    public async Task RejectsUserWithoutProfileAndSavesNothing(string identityUserId)
    {
        var result = await Handler().HandleAsync(identityUserId, ListingType.Offer, ValidCommand());

        Assert.False(result.Succeeded);
        Assert.Empty(listings.Saved);
    }

    [Theory]
    [InlineData("ab", "Grå sofa, god stand", ListingCategory.Furniture, "Odense")]
    [InlineData("Sofa", "Grå sofa, god stand", (ListingCategory)0, "Odense")]
    [InlineData("Sofa", "Grå sofa, god stand", (ListingCategory)99, "Odense")]
    [InlineData("Sofa", "Grå sofa, god stand", ListingCategory.Furniture, "A")]
    public async Task InvalidInputIsNotSaved(string title, string description, ListingCategory category, string city)
    {
        var command = new CreateListingCommand
            { Title = title, Description = description, Category = category, City = city };

        var result = await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, command);

        Assert.False(result.Succeeded);
        Assert.Empty(listings.Saved);
    }

    [Fact]
    public async Task ReturnsAllErrorsAtOnce()
    {
        var result = await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, new CreateListingCommand());

        // Titel, kategori og by. Beskrivelse er frivillig.
        Assert.Equal(3, result.Errors.Length);
    }

    [Fact]
    public async Task SavesListingWithoutDescription()
    {
        var command = ValidCommand();
        command.Description = null;

        var result = await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, command);

        Assert.True(result.Succeeded);
        Assert.Equal("", Assert.Single(listings.Saved).Description);
    }

    [Fact]
    public async Task RejectsTooLongDescription()
    {
        var command = ValidCommand();
        command.Description = new string('a', Listing.MaxDescriptionLength + 1);

        var result = await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, command);

        Assert.False(result.Succeeded);
        Assert.Empty(listings.Saved);
    }

    [Fact]
    public async Task InvalidInputIsRejectedBeforeLookingUpUser()
    {
        await Handler().HandleAsync(AlaaIdentityId, ListingType.Offer, new CreateListingCommand());

        Assert.False(users.WasCalled);
    }

    private class FakeUsers(User user) : IUserRepository
    {
        public bool WasCalled { get; private set; }

        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            return Task.FromResult(identityUserId == user.IdentityUserId ? user : null);
        }

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class RecordingListings : IListingRepository
    {
        public const int NewId = 42;
        public List<Listing> Saved { get; } = [];

        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default)
        {
            listing.Id = NewId; // som databasen ville gøre
            Saved.Add(listing);
            return Task.CompletedTask;
        }

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
