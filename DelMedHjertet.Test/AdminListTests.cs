using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Listings;
using Xunit;

namespace DelMedHjertet.Test;

// Admins to lister: alle opslag (AD6) og alle brugere (AD8).
public class AdminListTests
{
    private static readonly DateTime Now = new(2026, 10, 28, 10, 0, 0, DateTimeKind.Utc);
    private const string AdminIdentity = "identity-admin";
    private const string UserIdentity = "identity-bruger";

    private static readonly FakeRoles Roles = new(AdminIdentity);

    private static AdminListingSummary ListingRow(int id) =>
        new(id, ListingType.Offer, $"Ting {id}", "Odense", Now, "Bente", AdminListingStatus.Available);

    private static AdminUserSummary UserRow(int id) =>
        new(id, $"Bruger {id}", $"bruger{id}@test.dk", 0, IsAdmin: false);

    [Theory]
    [InlineData(UserIdentity)]
    [InlineData("")]
    public async Task NonAdminGetsNoListingsAndNothingIsRead(string identityUserId) // AD3, AD4
    {
        var queries = new FakeListingQueries([ListingRow(1)]);

        Assert.Null(await new ListAllListingsQueryHandler(Roles, queries).HandleAsync(identityUserId, 1));
        Assert.Null(queries.AskedSkip);
    }

    [Theory]
    [InlineData(UserIdentity)]
    [InlineData("")]
    public async Task NonAdminGetsNoUsersAndNothingIsRead(string identityUserId) // AD3, AD4
    {
        var queries = new FakeUserQueries([UserRow(1)]);

        Assert.Null(await new ListUsersQueryHandler(Roles, queries).HandleAsync(identityUserId, 1));
        Assert.Null(queries.AskedSkip);
    }

    [Fact]
    public async Task ListingsArePagedBy20() // AD6
    {
        var queries = new FakeListingQueries(Enumerable.Range(1, 41).Select(ListingRow).ToList()); // tre sider

        var page = await new ListAllListingsQueryHandler(Roles, queries).HandleAsync(AdminIdentity, 2);

        Assert.NotNull(page);
        Assert.Equal(20, queries.AskedSkip);
        Assert.Equal(21, queries.AskedTake); // én ekstra for at vide, om der er en næste side
        Assert.Equal(20, page.Listings.Count);
        Assert.True(page.HasPrevious);
        Assert.True(page.HasNext);
    }

    [Fact]
    public async Task UsersArePagedBy20() // AD8
    {
        var queries = new FakeUserQueries(Enumerable.Range(1, 5).Select(UserRow).ToList());

        var page = await new ListUsersQueryHandler(Roles, queries).HandleAsync(AdminIdentity, 1);

        Assert.NotNull(page);
        Assert.Equal(0, queries.AskedSkip);
        Assert.Equal(21, queries.AskedTake);
        Assert.Equal(5, page.Users.Count);
        Assert.False(page.HasPrevious);
        Assert.False(page.HasNext);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task InvalidPageGivesFirstPage(int page)
    {
        var queries = new FakeListingQueries([]);

        var result = await new ListAllListingsQueryHandler(Roles, queries).HandleAsync(AdminIdentity, page);

        Assert.Equal(1, result!.Page);
        Assert.Equal(0, queries.AskedSkip);
    }

    [Fact]
    public void UserSummaryHasNoPasswordHashOrSecurityStamp() // AD8, feltlås
    {
        var names = typeof(AdminUserSummary).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "Email", "Id", "IsAdmin", "ListingCount", "Name" }, names);
    }

    [Fact]
    public void ListingSummaryHasNoOwnerIdOrEmail() // AD6, feltlås
    {
        var names = typeof(AdminListingSummary).GetProperties()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);
        Assert.Equal(new[] { "City", "CreatedAtUtc", "Id", "OwnerName", "Status", "Title", "Type" }, names);
    }

    private class FakeRoles(params string[] admins) : IUserRoles
    {
        public Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(admins.Contains(identityUserId));
    }

    private class FakeListingQueries(IReadOnlyList<AdminListingSummary> stored) : IAdminListingQueries
    {
        public int? AskedSkip { get; private set; }
        public int? AskedTake { get; private set; }

        public Task<IReadOnlyList<AdminListingSummary>> GetListingPageAsync(int skip, int take,
            CancellationToken cancellationToken = default)
        {
            AskedSkip = skip;
            AskedTake = take;
            return Task.FromResult<IReadOnlyList<AdminListingSummary>>(stored.Skip(skip).Take(take).ToList());
        }
    }

    private class FakeUserQueries(IReadOnlyList<AdminUserSummary> stored) : IAdminUserQueries
    {
        public int? AskedSkip { get; private set; }
        public int? AskedTake { get; private set; }

        public Task<IReadOnlyList<AdminUserSummary>> GetUserPageAsync(int skip, int take,
            CancellationToken cancellationToken = default)
        {
            AskedSkip = skip;
            AskedTake = take;
            return Task.FromResult<IReadOnlyList<AdminUserSummary>>(stored.Skip(skip).Take(take).ToList());
        }
    }
}
