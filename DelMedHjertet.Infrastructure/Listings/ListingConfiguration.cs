using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DelMedHjertet.Infrastructure.Listings;

// Længderne kommer fra Domain, så reglerne kun står ét sted.
public class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> entity)
    {
        entity.ToTable("Listings");
        entity.HasKey(listing => listing.Id);
        entity.Property(listing => listing.Title).HasMaxLength(Listing.MaxTitleLength).IsRequired();
        entity.Property(listing => listing.Description).HasMaxLength(Listing.MaxDescriptionLength).IsRequired();
        entity.Property(listing => listing.City).HasMaxLength(Listing.MaxCityLength).IsRequired();
        entity.Property(listing => listing.Category).IsRequired();
        entity.Property(listing => listing.Status).IsRequired();
        entity.Property(listing => listing.Type).IsRequired();

        entity.Property(listing => listing.CreatedAtUtc).IsRequired().HasConversion(
            toDatabase => toDatabase,
            fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

        entity.HasIndex(listing => new { listing.Type, listing.Status, listing.CreatedAtUtc });

        entity.HasOne<User>().WithMany().HasForeignKey(listing => listing.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
