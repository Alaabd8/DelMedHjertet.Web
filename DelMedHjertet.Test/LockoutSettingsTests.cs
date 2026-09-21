using DelMedHjertet.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DelMedHjertet.Test;

public class LockoutSettingsTests
{
    private static IdentityOptions Options()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRegistrationInfrastructure("Server=test;Database=test");
        return services.BuildServiceProvider().GetRequiredService<IOptions<IdentityOptions>>().Value;
    }

    [Fact]
    public void LockoutIsEnabledForNewUsers() => Assert.True(Options().Lockout.AllowedForNewUsers);

    [Fact]
    public void LocksAfterFiveFailedAttempts() => Assert.Equal(5, Options().Lockout.MaxFailedAccessAttempts);

    [Fact]
    public void LocksForFifteenMinutes() =>
        Assert.Equal(TimeSpan.FromMinutes(15), Options().Lockout.DefaultLockoutTimeSpan);
}
