using DelMedHjertet.Infrastructure.Listings;
using DelMedHjertet.Infrastructure.Reservations;
using DelMedHjertet.Infrastructure.Users;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Data;

public class DelMedHjertetDbContext : IdentityDbContext<ApplicationUser>
{
    public DelMedHjertetDbContext(DbContextOptions<DelMedHjertetDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> UserProfiles => Set<User>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex").IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        builder.ApplyConfiguration(new UserConfiguration());
        builder.ApplyConfiguration(new ListingConfiguration());
        builder.ApplyConfiguration(new ReservationConfiguration());
    }
}
