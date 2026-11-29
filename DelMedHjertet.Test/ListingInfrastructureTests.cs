using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DelMedHjertet.Test;

// Tjekker, at registreringerne hænger sammen.
public class ListingInfrastructureTests
{
    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRegistrationInfrastructure("Server=test;Database=test");
        return services;
    }

    [Fact]
    public void ListingFeatureWorksWithoutCallingReservationFeature()
    {
        // Må ikke afhænge af, at nogen husker at kalde AddReservationInfrastructure.
        var services = Services();
        services.AddListingInfrastructure();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<GetListingQueryHandler>());
    }

    [Fact]
    public void EditAndDeleteHandlersCanBeCreated() // RS
    {
        // Redigér skal bruge IReservationRepository (RS5), også uden AddReservationInfrastructure.
        var services = Services();
        services.AddListingInfrastructure();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<EditListingCommandHandler>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DeleteListingCommandHandler>());
    }

    [Fact]
    public void ReservationRepositoryIsRegisteredOnceWhenBothFeaturesAreAdded()
    {
        var services = Services();
        services.AddListingInfrastructure();
        services.AddReservationInfrastructure();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IReservationRepository));
    }
}
