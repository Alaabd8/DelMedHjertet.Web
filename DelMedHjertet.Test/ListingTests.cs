using DelMedHjertet.Application.ListingApp;
using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Domain;
using DelMedHjertet.Domain.Entities;
using Xunit;

namespace DelMedHjertet.Test;

public class ListingTests
{
    private static readonly DateOnly Today = new(2026, 9, 20);

    private static Listing Create(string title = "Sofa", string description = "God stand",
        string city = "Odense", DateOnly? deadline = null, int ownerId = 1,
        ListingCategory category = ListingCategory.Moebler) =>
        new(ownerId, title, category, description, city, deadline ?? Today, Today);

    [Fact]
    public void DomainAcceptsDeadlineToday() => Assert.Equal(Today, Create(deadline: Today).PickupDeadline);

    [Fact]
    public void DomainRejectsDeadlineInThePast() =>
        Assert.Throws<DomainValidationException>(() => Create(deadline: Today.AddDays(-1)));

    [Theory]
    [InlineData("", "d", "c")]
    [InlineData("   ", "d", "c")]
    [InlineData("t", "", "c")]
    [InlineData("t", "d", "  ")]
    public void DomainRejectsBlankText(string title, string description, string city) =>
        Assert.Throws<DomainValidationException>(() => Create(title, description, city));

    [Fact]
    public void DomainRejectsTooLongTitle() =>
        Assert.Throws<DomainValidationException>(() => Create(title: new string('a', Listing.MaxTitleLength + 1)));

    [Fact]
    public void DomainRejectsUnknownCategory() =>
        Assert.Throws<DomainValidationException>(() => Create(category: (ListingCategory)99));

    [Fact]
    public void DomainRejectsMissingOwner() =>
        Assert.Throws<DomainValidationException>(() => Create(ownerId: 0));

    [Fact]
    public void DomainTrimsText()
    {
        var listing = Create(title: "  Sofa  ", city: " Odense ");
        Assert.Equal("Sofa", listing.Title);
        Assert.Equal("Odense", listing.City);
    }

    [Fact]
    public async Task HandlerSavesListingForTheOwner()
    {
        var repo = new FakeListings();
        var result = await Handler(repo, profileId: 7).HandleAsync("identity-1", Command());

        Assert.True(result.Succeeded);
        Assert.Equal(7, repo.Saved!.OwnerId);
    }

    [Fact]
    public async Task HandlerRejectsPastDeadlineWithoutSaving()
    {
        var repo = new FakeListings();
        var result = await Handler(repo, profileId: 7).HandleAsync("identity-1",
            Command(deadline: Today.AddDays(-1)));

        Assert.False(result.Succeeded);
        Assert.Contains("fortiden", result.Errors[0]);
        Assert.Null(repo.Saved);
    }

    [Fact]
    public async Task HandlerRejectsUnknownProfile()
    {
        var repo = new FakeListings();
        var result = await Handler(repo, profileId: null).HandleAsync("identity-1", Command());

        Assert.False(result.Succeeded);
        Assert.Null(repo.Saved);
    }

    [Fact]
    public async Task HandlerRejectsAnonymousUser()
    {
        var repo = new FakeListings();
        var result = await Handler(repo, profileId: 7).HandleAsync("", Command());

        Assert.False(result.Succeeded);
        Assert.Null(repo.Saved);
    }

    [Fact]
    public async Task ListHandlerPassesTodayAndCategoryToRepository()
    {
        var repo = new FakeListings();
        await new ListListingsHandler(repo, new FixedClock()).HandleAsync(ListingCategory.Mad);

        Assert.Equal(Today, repo.QueriedToday);
        Assert.Equal(ListingCategory.Mad, repo.QueriedCategory);
    }

    private static CreateListingCommand Command(DateOnly? deadline = null) => new()
    {
        Title = "Sofa", Category = ListingCategory.Moebler, Description = "God stand",
        City = "Odense", PickupDeadline = deadline ?? Today.AddDays(3)
    };

    private static CreateListingHandler Handler(FakeListings repo, int? profileId) =>
        new(new FakeProfiles(profileId), repo, new FixedClock());

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 9, 20, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class FakeProfiles(int? id) : IUserProfiles
    {
        public Task<int?> FindProfileIdAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(id);
    }

    private sealed class FakeListings : IListingRepository
    {
        public Listing? Saved { get; private set; }
        public DateOnly QueriedToday { get; private set; }
        public ListingCategory? QueriedCategory { get; private set; }

        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default)
        {
            Saved = listing;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ListingSummary>> ListOpenAsync(ListingCategory? category, DateOnly today,
            CancellationToken cancellationToken = default)
        {
            QueriedCategory = category;
            QueriedToday = today;
            return Task.FromResult<IReadOnlyList<ListingSummary>>([]);
        }
    }
}
