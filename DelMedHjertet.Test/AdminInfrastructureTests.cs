using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Infrastructure;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DelMedHjertet.Test;

// Konfigurationstest ligesom ListingInfrastructureTests: tjekker, at admin-registreringerne hænger sammen.
public class AdminInfrastructureTests
{
    private static ServiceProvider Provider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection(); // UserManager skal bruge den. I appen kommer den fra værten (Web og API)
        services.AddRegistrationInfrastructure("Server=test;Database=test");
        services.AddListingInfrastructure();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AdminHandlersCanBeCreated()
    {
        using var provider = Provider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ListAllListingsQueryHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<RemoveListingCommandHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ListUsersQueryHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DeleteUserCommandHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AdminRoleSync>());
    }

    [Fact]
    public void RolesAreCheckedThroughIdentity() // AD4, AD5
    {
        using var provider = Provider();
        using var scope = provider.CreateScope();

        Assert.IsType<IdentityUserRoles>(scope.ServiceProvider.GetRequiredService<IUserRoles>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>());
    }

    [Fact]
    public void RoleNameIsAdmin() =>
        // API'ets politik og Web bruger samme konstant. Ændres teksten, mister eksisterende admins rollen.
        Assert.Equal("Admin", Roles.Admin);
}
