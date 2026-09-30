using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using Xunit;

namespace DelMedHjertet.Test;

public class ListActiveListingsTests
{
    private static readonly DateTime Now = new(2026, 9, 29, 10, 0, 0, DateTimeKind.Utc);

    private static List<Listing> Listings(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new Listing(7, ListingType.Offer, $"Ting {i}", "Beskrivelse", ListingCategory.Other, "Odense", Now) { Id = i })
            .ToList();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task InvalidPageBecomesPageOne(int page)
    {
        var repository = new FakeListings(Listings(3));

        var result = await new ListActiveListingsQueryHandler(repository).HandleAsync(ListingType.Offer, page);

        Assert.Equal(1, result.Page);
        Assert.Equal(0, repository.Skip);
        Assert.False(result.HasPrevious);
    }

    [Fact]
    public async Task AlwaysAsksForTwelvePlusOne()
    {
        var repository = new FakeListings(Listings(3));

        await new ListActiveListingsQueryHandler(repository).HandleAsync(ListingType.Offer, 3);

        Assert.Equal(24, repository.Skip);
        Assert.Equal(13, repository.Take); // 12 + én for at se, om der er en næste side
    }

    [Theory]
    [InlineData(ListingType.Offer)]
    [InlineData(ListingType.Wanted)]
    public async Task AsksTheRepositoryForTheChosenTypeOnly(ListingType type)
    {
        // F6: "Gives væk" beder om Offer, så forespørgsler aldrig kommer med.
        var repository = new FakeListings(Listings(3));

        await new ListActiveListingsQueryHandler(repository).HandleAsync(type, 1);

        Assert.Equal(type, repository.Type);
    }

    [Fact]
    public async Task ThirteenFoundGivesTwelveAndANextPage()
    {
        var result = await new ListActiveListingsQueryHandler(new FakeListings(Listings(13))).HandleAsync(ListingType.Offer, 1);

        Assert.Equal(12, result.Listings.Count);
        Assert.True(result.HasNext);
    }

    [Fact]
    public async Task TwelveFoundGivesNoNextPage()
    {
        var result = await new ListActiveListingsQueryHandler(new FakeListings(Listings(12))).HandleAsync(ListingType.Offer, 1);

        Assert.Equal(12, result.Listings.Count);
        Assert.False(result.HasNext);
    }

    [Fact]
    public async Task PageTwoHasAPreviousPage()
    {
        var result = await new ListActiveListingsQueryHandler(new FakeListings([])).HandleAsync(ListingType.Offer, 2);

        Assert.True(result.HasPrevious);
        Assert.Empty(result.Listings);
    }

    [Fact]
    public async Task HugePageIsEmptyWithoutAskingTheDatabase()
    {
        var repository = new FakeListings(Listings(3));

        var result = await new ListActiveListingsQueryHandler(repository).HandleAsync(ListingType.Offer, int.MaxValue);

        Assert.Empty(result.Listings);
        Assert.False(repository.WasCalled);
    }

    [Fact]
    public async Task SummaryHasTheListingsFields()
    {
        var result = await new ListActiveListingsQueryHandler(new FakeListings(Listings(1))).HandleAsync(ListingType.Offer, 1);

        var summary = Assert.Single(result.Listings);
        Assert.Equal(new ListingSummary(1, "Ting 1", ListingCategory.Other, "Odense", Now), summary);
    }

    [Fact]
    public void SummaryContainsOnlyFiveFields()
    {
        // GV8: ingen ejer, e-mail eller beskrivelse i listen.
        var names = typeof(ListingSummary).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "Category", "City", "CreatedAtUtc", "Id", "Title" }, names);
    }

    private class FakeListings(List<Listing> stored) : IListingRepository
    {
        public bool WasCalled { get; private set; }
        public ListingType? Type { get; private set; }
        public int Skip { get; private set; }
        public int Take { get; private set; }

        public Task<IReadOnlyList<Listing>> GetActivePageAsync(ListingType type, int skip, int take,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            Type = type;
            Skip = skip;
            Take = take;
            return Task.FromResult<IReadOnlyList<Listing>>(stored.Take(take).ToList());
        }

        public Task<Listing?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Listing>> GetByOwnerAsync(int ownerId, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(Listing listing, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
