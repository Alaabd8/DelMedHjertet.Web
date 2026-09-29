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
        // X1: Status er et samtidighedstoken. EF gemmer kun en ændring, hvis status stadig er den, der blev læst
        // (UPDATE ... WHERE Id = @id AND Status = @gammelStatus). To samtidige annulleringer: kun den første lykkes.
        entity.Property(reservation => reservation.Status).IsRequired().IsConcurrencyToken();

        // SQL Server gemmer ikke, at tiden er UTC. Samme løsning som på Listing.
        entity.Property(reservation => reservation.CreatedAtUtc).IsRequired().HasConversion(
            toDatabase => toDatabase,
            fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));

        // AR6: tom, så længe reservationen er aktiv. Samme UTC-løsning som CreatedAtUtc, bare for en tom værdi.
        entity.Property(reservation => reservation.CancelledAtUtc).HasConversion(
            toDatabase => toDatabase,
            fromDatabase => fromDatabase.HasValue
                ? DateTime.SpecifyKind(fromDatabase.Value, DateTimeKind.Utc)
                : fromDatabase);

        // AR6: rollen (Reserver eller Owner), ikke et bruger-id. Derfor ingen ny fremmednøgle, der kan blokere
        // "Slet konto".
        entity.Property(reservation => reservation.CancelledBy);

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
