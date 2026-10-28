# Reservationsforløb

Forenklet forløb efter autentifikation. Tidlige afvisninger og opslag af bruger/listing er samlet for at holde diagrammet læsbart.

```mermaid
sequenceDiagram
    participant API as ReservationsController
    participant H as ReserveListingCommandHandler
    participant R as Reservation
    participant DB as Repository og database
    API->>H: HandleAsync(identityUserId, listingId)
    H->>DB: Hent bruger, opslag og reservationsstatus
    DB-->>H: Data til validering
    H->>R: Create(listing, userId, nowUtc)
    R-->>H: Reservation
    H->>DB: AddAsync(reservation)
    alt Indsættelse lykkes
        DB-->>H: Gemt
        H-->>API: Reserved
    else Unikhedskonflikt
        DB-->>H: ListingAlreadyReservedException
        H->>DB: Hent vinder eller afhentningsstatus
        DB-->>H: Aktuel status
        H-->>API: Egen reservation, konflikt eller afhentet
    end
```

Brugeridentiteten skal komme fra den autentificerede kontekst. Handleren afviser blandt andet eget opslag og Wanted-opslag. Det unikke indeks er nødvendigt, fordi to kald ellers begge kan læse, at opslaget er ledigt. Gentagelse fra den samme bruger kan returnere den allerede oprettede reservation.

Se [specifikationen](../reserver-annonce.md) og [klassediagrammet](klassediagram.md). Diagrammet beskriver kode, ikke en gennemført testkørsel.
