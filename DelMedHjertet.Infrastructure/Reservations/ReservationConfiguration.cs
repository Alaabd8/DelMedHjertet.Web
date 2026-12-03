using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DelMedHjertet.Infrastructure.Reservations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> entity)
    {
        entity.ToTable("Reservations");
        entity.HasKey(reservation => reservation.Id);
        entity.Property(reservation => reservation.Status).IsRequired().IsConcurrencyToken();

        entity.Property(reservation => reservation.CreatedAtUtc).IsRequired().HasConversion(
            toDatabase => toDatabase,
            fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

        entity.Property(reservation => reservation.CancelledAtUtc).HasConversion(
            toDatabase => toDatabase,
            fromDatabase => fromDatabase.HasValue
                ? DateTime.SpecifyKind(fromDatabase.Value, DateTimeKind.Utc)
                : fromDatabase);

        entity.Property(reservation => reservation.CancelledBy);

        entity.Property(reservation => reservation.PickedUpAtUtc).HasConversion(
            toDatabase => toDatabase,
            fromDatabase => fromDatabase.HasValue
                ? DateTime.SpecifyKind(fromDatabase.Value, DateTimeKind.Utc)
                : fromDatabase);

        // Annullerede tæller ikke, så en annonce kan reserveres igen efter en annullering.
        entity.HasIndex(reservation => reservation.ListingId)
            .IsUnique()
            .HasFilter($"[Status] IN ({(int)ReservationStatus.Active}, {(int)ReservationStatus.PickedUp})")
            .HasDatabaseName("IX_Reservations_ListingId_ActiveOrPickedUp");

        entity.HasIndex(reservation => new { reservation.ReservedById, reservation.Status });

        entity.HasOne<Listing>().WithMany().HasForeignKey(reservation => reservation.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        // SQL Server tillader ikke to cascade-veje fra en bruger til Reservations. Derfor NoAction her.
        // Brugerens egne reservationer slettes i UserRepository.DeleteAsync, før profilen slettes.
        entity.HasOne<User>().WithMany().HasForeignKey(reservation => reservation.ReservedById)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
