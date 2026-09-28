using DelMedHjertet.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DelMedHjertet.Infrastructure.Users;

// Al databaseopsætning for brugerprofilen samlet ét sted, ligesom ListingConfiguration.
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("UserProfiles");
        entity.HasKey(user => user.Id);
        entity.Property(user => user.IdentityUserId).HasMaxLength(450).IsRequired();
        entity.HasIndex(user => user.IdentityUserId).IsUnique();
        entity.Property(user => user.Name).HasMaxLength(User.MaxNameLength).IsRequired();
        entity.HasOne<ApplicationUser>().WithOne().HasForeignKey<User>(user => user.IdentityUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
