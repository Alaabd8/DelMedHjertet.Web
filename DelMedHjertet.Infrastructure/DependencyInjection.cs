using DelMedHjertet.Application.ListingApp;
using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Infrastructure.Database;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DelMedHjertet.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRegistrationInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DelMedHjertetDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = true;
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        }).AddEntityFrameworkStores<DelMedHjertetDbContext>()
          .AddSignInManager()
          .AddDefaultTokenProviders();

        services.AddScoped<IUserRegistration, IdentityUserRegistration>();
        services.AddScoped<UserCommandHandler>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IUserProfiles, UserProfiles>();
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<CreateListingHandler>();
        services.AddScoped<ListListingsHandler>();
        return services;
    }
}
