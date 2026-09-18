using DelMedHjertet.Domain.Entities;
using DelMedHjertet.Infrastructure;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DelMedHjertet.Test;

public class IdentityRegistrationTests
{
    [Fact]
    public async Task SavesHashedPasswordAndProfileAndRejectsDuplicateEmail()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>(o => o.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var registration = new IdentityUserRegistration(manager, db);
        const string password = "Test-password-123!";
        var result = await registration.CreateAsync(new User("first", "Alaa"), "a@example.com", password);
        Assert.True(result.Succeeded);
        var account = await manager.FindByIdAsync("first");
        Assert.NotNull(account);
        Assert.NotEqual(password, account.PasswordHash);
        Assert.True(await manager.CheckPasswordAsync(account, password));
        Assert.Equal("Alaa", (await db.UserProfiles.SingleAsync()).Name);

        var duplicate = await registration.CreateAsync(new User("second", "Other"), "A@EXAMPLE.COM", password);
        Assert.False(duplicate.Succeeded);
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.Equal(1, await db.UserProfiles.CountAsync());
    }

    [Fact]
    public async Task ProfileWriteFailureRollsBackIdentityAccount()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER RejectProfile BEFORE INSERT ON UserProfiles BEGIN SELECT RAISE(ABORT, 'forced failure'); END;");
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var registration = new IdentityUserRegistration(manager, db);
        await Assert.ThrowsAsync<DbUpdateException>(() => registration.CreateAsync(
            new User("rollback", "Alaa"), "rollback@example.com", "Test-password-123!"));
        db.ChangeTracker.Clear();
        Assert.Empty(await db.Users.ToListAsync());
        Assert.Empty(await db.UserProfiles.ToListAsync());
    }
}
