using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class UpdateNameTests
{
    private const string AlaaIdentity = "identity-alaa";

    private readonly User alaa = new(AlaaIdentity, "Alaa") { Id = 7 };
    private FakeUsers users = null!;

    private UpdateNameCommandHandler Handler()
    {
        users = new FakeUsers(alaa);
        return new UpdateNameCommandHandler(users);
    }

    [Fact]
    public async Task ChangesOwnNameTrimmed() // MS4
    {
        var result = await Handler().HandleAsync(AlaaIdentity, new UpdateNameCommand { Name = "  Alaa Hadi " });

        Assert.True(result.Succeeded);
        Assert.Equal("Alaa Hadi", result.Name);
        Assert.Equal("Alaa Hadi", Assert.Single(users.Updated).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyNameIsRejectedAndNothingIsSaved(string name) // MS4
    {
        var result = await Handler().HandleAsync(AlaaIdentity, new UpdateNameCommand { Name = name });

        Assert.False(result.Succeeded);
        Assert.Empty(users.Updated);
        Assert.Equal("Alaa", alaa.Name);
    }

    [Fact]
    public async Task TooLongNameIsRejected() // MS4
    {
        var result = await Handler().HandleAsync(AlaaIdentity,
            new UpdateNameCommand { Name = new string('a', User.MaxNameLength + 1) });

        Assert.False(result.Succeeded);
        Assert.Empty(users.Updated);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ukendt-bruger")]
    public async Task UnknownUserIsRejected(string identityUserId)
    {
        var result = await Handler().HandleAsync(identityUserId, new UpdateNameCommand { Name = "Nyt navn" });

        Assert.False(result.Succeeded);
        Assert.Empty(users.Updated);
    }

    [Fact]
    public void CommandHasNoUserId()
    {
        // MS5: kommandoen har kun navnet. Hvilken bruger kommer fra tokenet, så der er intet id at ændre (IDOR).
        Assert.Equal(new[] { "Name" }, typeof(UpdateNameCommand).GetProperties().Select(property => property.Name));
    }

    [Fact]
    public async Task ProfileShowsOwnName()
    {
        var profile = await new GetMyProfileQueryHandler(new FakeUsers(alaa)).HandleAsync(AlaaIdentity);

        Assert.Equal(new MyProfile("Alaa"), profile);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ukendt-bruger")]
    public async Task UnknownUserHasNoProfile(string identityUserId) =>
        Assert.Null(await new GetMyProfileQueryHandler(new FakeUsers(alaa)).HandleAsync(identityUserId));

    private class FakeUsers(params User[] stored) : IUserRepository
    {
        public List<User> Updated { get; } = [];

        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(user => user.IdentityUserId == identityUserId));

        public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
        {
            Updated.Add(user);
            return Task.CompletedTask;
        }

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task DeleteAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
