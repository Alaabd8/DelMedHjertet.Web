using DelMedHjertet.Infrastructure.Users;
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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex").IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        builder.Entity<User>(entity =>
        {
            entity.ToTable("UserProfiles");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.IdentityUserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(user => user.IdentityUserId).IsUnique();
            entity.Property(user => user.Name).HasMaxLength(User.MaxNameLength).IsRequired();
            entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<User>(user => user.IdentityUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
