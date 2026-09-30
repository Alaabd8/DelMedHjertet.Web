using DelMedHjertet.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DelMedHjertet.Test;

public class SecurityStampValidatorSettingsTests
{
    private static SecurityStampValidatorOptions Options()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRegistrationInfrastructure("Server=test;Database=test");
        return services.BuildServiceProvider().GetRequiredService<IOptions<SecurityStampValidatorOptions>>().Value;
    }

    [Fact]
    public void ValidatesSecurityStampEveryFiveMinutes() => // P2 (Min side), før 30 minutter (G5)
        Assert.Equal(TimeSpan.FromMinutes(5), Options().ValidationInterval);
}
