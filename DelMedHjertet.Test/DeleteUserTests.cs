using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Users;
using Xunit;

namespace DelMedHjertet.Test;

public class DeleteUserTests
{
    private const string AdminIdentity = "identity-admin";
    private const string OtherAdminIdentity = "identity-admin2";
    private const string UserIdentity = "identity-bruger";

    private static readonly User Admin = new(AdminIdentity, "Admin") { Id = 1 };
    private static readonly User OtherAdmin = new(OtherAdminIdentity, "Admin 2") { Id = 2 };
    private static readonly User Bente = new(UserIdentity, "Bente") { Id = 3 };

    private FakeUsers users = null!;

    private DeleteUserCommandHandler Handler()
    {
        users = new FakeUsers(Admin, OtherAdmin, Bente);
        return new DeleteUserCommandHandler(new FakeRoles(AdminIdentity, OtherAdminIdentity), users);
    }

    [Fact]
    public async Task AdminDeletesUser() // AD9
    {
        var result = await Handler().HandleAsync(AdminIdentity, Bente.Id);

        Assert.Equal(DeleteUserResult.Deleted, result);
        Assert.Same(Bente, Assert.Single(users.Deleted));
    }

    [Theory]
    [InlineData(UserIdentity)]
    [InlineData("")]
    public async Task NonAdminIsForbiddenAndNothingIsDeleted(string identityUserId) // AD3, AD4
    {
        var result = await Handler().HandleAsync(identityUserId, OtherAdmin.Id);

        Assert.Equal(DeleteUserResult.Forbidden, result);
        Assert.Empty(users.Deleted);
    }

    [Fact]
    public async Task NonAdminCannotSeeWhetherUserExists() // AD4
    {
        Assert.Equal(await Handler().HandleAsync(UserIdentity, Admin.Id), await Handler().HandleAsync(UserIdentity, 999));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task UnknownUserIsNotFound(int userId) =>
        Assert.Equal(DeleteUserResult.NotFound, await Handler().HandleAsync(AdminIdentity, userId));

    [Fact]
    public async Task AdminCannotDeleteSelf() // AD10
    {
        var result = await Handler().HandleAsync(AdminIdentity, Admin.Id);

        Assert.Equal(DeleteUserResult.CannotDeleteSelf, result);
        Assert.Empty(users.Deleted);
    }

    [Fact]
    public async Task AdminCannotDeleteAnotherAdmin() // AD10
    {
        var result = await Handler().HandleAsync(AdminIdentity, OtherAdmin.Id);

        Assert.Equal(DeleteUserResult.CannotDeleteAdmin, result);
        Assert.Empty(users.Deleted);
    }

    [Fact]
    public async Task RemovedRoleIsRespectedImmediately() // AD5
    {
        // Rollen spørges i "databasen" ved hvert kald. Uden rollen hjælper et gyldigt token ikke.
        var handler = new DeleteUserCommandHandler(new FakeRoles(), users = new FakeUsers(Admin, Bente));

        Assert.Equal(DeleteUserResult.Forbidden, await handler.HandleAsync(AdminIdentity, Bente.Id));
        Assert.Empty(users.Deleted);
    }

    private class FakeRoles(params string[] admins) : IUserRoles
    {
        public Task<bool> IsAdminAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(admins.Contains(identityUserId));
    }

    private class FakeUsers(params User[] stored) : IUserRepository
    {
        public List<User> Deleted { get; } = [];

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(stored.FirstOrDefault(user => user.Id == id));

        public Task DeleteAsync(User user, CancellationToken cancellationToken = default)
        {
            Deleted.Add(user);
            return Task.CompletedTask;
        }

        public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
