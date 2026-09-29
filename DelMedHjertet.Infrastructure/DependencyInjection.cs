using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Infrastructure.Reservations;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Infrastructure.Listings;
using DelMedHjertet.Infrastructure.Users;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DelMedHjertet.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRegistrationInfrastructure(this IServiceCollection services, string connectionString,
        bool requireConfirmedAccount = true)
    {
        services.AddDbContext<DelMedHjertetDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = requireConfirmedAccount;
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            options.Password.RequiredLength = PasswordRules.MinLength;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<DelMedHjertetDbContext>()
          .AddSignInManager()
          .AddDefaultTokenProviders();

        // G5: hvor tit et cookie-baseret sikkerhedsstempel tjekkes mod databasen (SecurityStampValidator).
        // Sat eksplicit som en bevidst værdi frem for Identitys uskrevne standard — matcher
        // IdentityRevalidatingAuthenticationStateProvider.RevalidationInterval i Web-laget.
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(30);
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRegistration, IdentityUserRegistration>();
        services.AddScoped<UserCommandHandler>();
        return services;
    }

    // Kun det, Opret annonce bruger. Kræver, at AddRegistrationInfrastructure har registreret databasen.
    public static IServiceCollection AddListingInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<CreateListingCommandHandler>();
        services.AddScoped<GetListingQueryHandler>();
        // GetListingQueryHandler viser, om en annonce er reserveret (RV7), så den skal kunne få repositoryet,
        // også hvis AddReservationInfrastructure ikke er kaldt. TryAdd registrerer det kun én gang.
        services.TryAddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<ListActiveListingsQueryHandler>();
        return services;
    }

    // Kun det, Reservér annonce bruger. Kræver, at AddRegistrationInfrastructure har registreret databasen.
    public static IServiceCollection AddReservationInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<ReserveListingCommandHandler>();
        services.AddScoped<GetReservationQueryHandler>();
        services.AddScoped<CancelReservationCommandHandler>();
        services.AddScoped<MarkPickedUpCommandHandler>();
        return services;
    }
}
