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
        }).AddRoles<IdentityRole>() // Admin (AD17). Tabellerne fandtes allerede fra skabelonen
          .AddEntityFrameworkStores<DelMedHjertetDbContext>()
          .AddSignInManager()
          .AddDefaultTokenProviders();

        // G5 og P2: hvor tit et cookie-baseret sikkerhedsstempel tjekkes mod databasen (SecurityStampValidator).
        // Efter log ud eller skift af adgangskode er en stjålet cookie ugyldig senest efter dette interval.
        // Sat ned fra 30 til 5 minutter (P2, Min side). Matcher
        // IdentityRevalidatingAuthenticationStateProvider.RevalidationInterval i Web-laget.
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(5);
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRegistration, IdentityUserRegistration>();
        services.AddScoped<UserCommandHandler>();
        services.AddScoped<GetMyProfileQueryHandler>();
        services.AddScoped<UpdateNameCommandHandler>();

        // Admin. Rollen tjekkes i databasen af hver handler (AD4, AD5).
        services.AddScoped<IUserRoles, IdentityUserRoles>();
        services.AddScoped<IAdminUserQueries, AdminUserQueries>();
        services.AddScoped<AdminRoleSync>();
        services.AddScoped<ListUsersQueryHandler>();
        services.AddScoped<DeleteUserCommandHandler>();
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
        services.AddScoped<ListMyListingsQueryHandler>();

        // Redigér og slet egne opslag (RS). Redigér bruger IReservationRepository (RS5), som er registreret ovenfor.
        services.AddScoped<EditListingCommandHandler>();
        services.AddScoped<DeleteListingCommandHandler>();

        // Admin. IUserRoles kommer fra AddRegistrationInfrastructure.
        services.AddScoped<IAdminListingQueries, AdminListingQueries>();
        services.AddScoped<ListAllListingsQueryHandler>();
        services.AddScoped<RemoveListingCommandHandler>();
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
