# Klassediagram

Udvalgte domæneklasser og medlemmer; ikke en fuldstændig liste over konstruktører, validering eller enums. Relationerne udtrykker id-referencer, ikke nødvendigvis navigationsegenskaber i C#.

```mermaid
classDiagram
    EntityBase <|-- User
    EntityBase <|-- Listing
    EntityBase <|-- Reservation
    User "1" <-- "0..*" Listing : OwnerId
    User "1" <-- "0..*" Reservation : ReservedById
    Listing "1" <-- "0..*" Reservation : ListingId
    class EntityBase {
        int Id
    }
    class User {
        string IdentityUserId
        string Name
        ChangeName(string name)
    }
    class Listing {
        int OwnerId
        ListingType Type
        string Title
        ListingStatus Status
        Remove()
    }
    class Reservation {
        int ListingId
        int ReservedById
        ReservationStatus Status
        DateTime CreatedAtUtc
        Create(Listing listing, int reservedById, DateTime nowUtc) Reservation
        Cancel(int userId, int listingOwnerId, DateTime nowUtc)
        CancelByAdmin(DateTime nowUtc)
        MarkPickedUp(int userId, int listingOwnerId, DateTime nowUtc)
    }
```

Reservation.Create kontrollerer blandt andet opslagstype og ejerskab. CancelByAdmin kender ikke roller: kaldet skal autoriseres i Application. Private settere beskytter de viste entitetsfelter mod direkte ændringer; diagrammet angiver ikke adgangsmodifikatorer.

Kilder: Domain/Users/User.cs, Domain/Listings/Listing.cs og Domain/Reservations/Reservation.cs under projektet DelMedHjertet.Domain. Samtidighedsreglerne for lagring er beskrevet i Infrastructure/Reservations/ReservationConfiguration.cs under DelMedHjertet.Infrastructure.
