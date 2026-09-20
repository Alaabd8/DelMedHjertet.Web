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
        }).AddEntityFrameworkStores<DelMedHjertetDbContext>()
          .AddSignInManager()
          .AddDefaultTokenProviders();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRegistration, IdentityUserRegistration>();
        services.AddScoped<UserCommandHandler>();
        return services;
    }
}
