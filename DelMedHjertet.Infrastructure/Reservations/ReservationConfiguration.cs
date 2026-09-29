using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Domain.Reservations;
using DelMedHjertet.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DelMedHjertet.Infrastructure.Reservations;

// Al databaseopsætning for Reservation samlet ét sted.
public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> entity)
    {
        entity.ToTable("Reservations");
        entity.HasKey(reservation => reservation.Id);
        entity.Property(reservation => reservation.Status).IsRequired();

        // SQL Server gemmer ikke, at tiden er UTC. Samme løsning som på Listing.
        entity.Property(reservation => reservation.CreatedAtUtc).IsRequired().HasConversion(
            toDatabase => toDatabase,
            fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

        // RV5 og RV6: højst én aktiv reservation pr. annonce. Databasen afviser nummer to, også når to anmodninger
        // kommer samtidig. Filteret gør, at annullerede reservationer (senere) ikke tæller med.
        entity.HasIndex(reservation => reservation.ListingId)
            .IsUnique()
            .HasFilter($"[Status] = {(int)ReservationStatus.Active}")
            .HasDatabaseName("IX_Reservations_ListingId_Active");

        // RV8: tæller brugerens aktive reservationer uden at læse hele tabellen.
        entity.HasIndex(reservation => new { reservation.ReservedById, reservation.Status });

        // Slettes annoncen, slettes dens reservationer også.
        entity.HasOne<Listing>().WithMany().HasForeignKey(reservation => reservation.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        // SQL Server tillader ikke to cascade-veje fra en bruger til Reservations (brugeren → annoncer →
        // reservationer, og brugeren → reservationer). Derfor NoAction her. Brugerens egne reservationer slettes i
        // UserRepository.DeleteAsync, før profilen slettes.
        entity.HasOne<User>().WithMany().HasForeignKey(reservation => reservation.ReservedById)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
