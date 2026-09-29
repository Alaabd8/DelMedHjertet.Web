# Reservér annonce: specifikation

**Status:** GODKENDT af Alaa (2026-09-29), inklusive alle fem beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `reserver-annonce-valgfag.md`.

## Formål (brugerhistorie)
Som bruger, der er logget ind, vil jeg **reservere en ting, der gives væk**, så andre kan se, at den er taget, og
ejeren ved, at nogen kommer efter den.

Fra MVP'en: "én aktiv reservation pr. annonce, annullér, ejer markerer afhentet".

## Afgrænsning
**Med:** knappen "Reservér" på detaljesiden for en annonce. Annoncen får status "Reserveret", forsvinder fra "Gives
væk" og viser "Reserveret" på detaljesiden.

**Ikke med (bevidst, egne features bagefter):**
- **Annullér reservation** (den, der reserverede).
- **Markér som afhentet** (ejeren).
- Hvem der har reserveret (vises for ejeren i "Mine opslag").
- Kontakt mellem brugerne.

**Kendt følge af afgrænsningen:** Indtil "Annullér" er bygget, kan en reservation ikke fortrydes. Derfor bør
"Annullér" være næste feature.

## Den store beslutning: `Reservation` er sin egen entitet (valgt af Alaa)
Princip: **én entitet, én mappe i hvert lag** (`Users`, `Listings`, `Reservations`), for overblikkets skyld. En
reservation har også sin egen livscyklus (oprettet, annulleret, afhentet), så den er et selvstændigt begreb.

`Reservation : EntityBase` har `ListingId`, `ReservedById` (User.Id), `CreatedAtUtc` og `Status` (`Active` nu,
`Cancelled` og `PickedUp` i de næste features).

**Én kilde til sandheden:** Annoncens egen status ændres ikke. Om en annonce er reserveret, afgøres af, om der findes
en aktiv reservation for den. Så gemmes kun én række (reservationen), og der er ingen transaktion over to tabeller,
der kan gå halvt galt.

## Problemet med samtidighed (race condition)
To brugere åbner samme annonce og trykker "Reservér" næsten samtidig. Begge ser "ingen aktiv reservation", og begge
gemmer. Uden beskyttelse findes der to aktive reservationer, og begge tror, de fik tingen.

**Løsning: et unikt, filtreret indeks i databasen:** `UNIQUE (ListingId) WHERE Status = Active`. Databasen kan
ikke have to aktive reservationer for samme annonce. Den anden gemning fejler med en unik-fejl (2601/2627, ligesom ved
dublet-e-mail i Brugeroprettelse), og brugeren får "Annoncen er allerede reserveret". Handleren tjekker også først
(for en pæn besked), men det er databasen, der garanterer reglen.

## Løsning i lagene (hver med mappen `Reservations/`)

| Lag | `Reservations/` | Ændring uden for mappen |
|---|---|---|
| Domain | `Reservation`, `ReservationStatus`. `Reservation.Create(listing, reservedById, nowUtc)` afviser forespørgsler, ikke-aktive annoncer og egen annonce | Ingen |
| Application | `IReservationRepository` (GetById, Add, Update, Delete, ligesom de andre, plus `HasActiveForListingAsync` og `CountActiveByUserAsync`), `ReserveListingCommandHandler`, `ReserveListingResult` | `ListingDetails` får `IsReserved`. `GetListingQueryHandler` spørger `IReservationRepository` |
| Infrastructure | `Reservation`-tabel, `ReservationConfiguration` (fremmednøgler og det filtrerede unikke indeks), `ReservationRepository` (oversætter unik-fejlen), DI | `GetActivePageAsync` udelader annoncer med en aktiv reservation. Migration |
| API | `ReservationsController`: `POST /api/listings/{id}/reservation`, `[Authorize]`, rate limiting pr. bruger. Svar 200, 400, 404, 409 | Ingen |
| Web | `ReservationApiClient.ReserveAsync` med token | Knappen og mærket på detaljesiden |

**Hvad med sletning?** Slettes en annonce eller en bruger, skal reservationerne også væk. Fremmednøglen fra
`Reservation` til `Listing` får cascade (samme princip som V4). Fremmednøglen til den, der reserverede, kan ikke også
have cascade i SQL Server (flere cascade-veje), så den håndteres ved sletning af en bruger. Det løses i
Infrastructure-laget og står i migrationen.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| RV1 | Kun brugere, der er logget ind, kan reservere | Uden login er knappen der ikke, og `POST` uden token giver 401 | A01 / A07 |
| RV2 | Den, der reserverer, kommer fra tokenet | `ReservedById` sættes altid fra tokenet. Intet felt i forespørgslen kan ændre det | A01 |
| RV3 | Kun annoncer kan reserveres | En forespørgsel (`Wanted`) kan ikke reserveres: 400 | A04 |
| RV4 | Man kan ikke reservere sin egen annonce | Ejeren får 400 "Du kan ikke reservere din egen annonce" | A01 / A04 |
| RV5 | Én aktiv reservation pr. annonce | En annonce, der allerede er reserveret, giver 409 "Annoncen er allerede reserveret" | A04 |
| RV6 | Samtidige reservationer | To samtidige forsøg på samme annonce: præcis ét lykkes, det andet får 409. Afgøres af databasen (unikt, filtreret indeks) | A04 |
| RV7 | Reserverede annoncer | Forsvinder fra "Gives væk". Detaljesiden viser dem stadig, med mærket "Reserveret" og uden knap (ændrer S4) | Funktion |
| RV8 | Grænse for aktive reservationer | En bruger kan højst have 3 aktive reservationer. Nr. 4 giver 400 med en dansk besked | A04 (en bruger kan ikke tømme listen) |
| RV9 | Rate limiting | Højst 20 reservationsforsøg i timen pr. bruger. Derefter 429 og dansk besked | A04 |
| RV10 | Ukendt eller skjult annonce | Ukendt id, id ≤ 0 og annoncer, der ikke kan vises, giver 404 | A01 / A05 |
| RV11 | Anti-CSRF | Knappen sender en formular med antiforgery-token. Uden token: 400 | A01 |
| RV12 | Neutral logning | Loggen har kun annonce-id og bruger-id | A09 |
| RV13 | Dansk og tydelig side | Knappen "Reservér", derefter "Du har reserveret denne annonce", og mærket "Reserveret" | Brugbarhed |
| RV14 | Dobbeltklik er ikke en fejl (W2) | Reserverer samme bruger en annonce, som brugeren allerede selv har reserveret, er svaret en succes, og der gemmes ikke en ny reservation | Brugbarhed |
| RV15 | Ejeren ser, hvem der har reserveret (W4) | På detaljesiden ser ejeren "Reserveret af {navn}" og datoen | Funktion |
| RV16 | Kun ejeren og den, der reserverede | `GET /api/listings/{id}/reservation` kræver token. Ejeren får navnet, den, der reserverede, får "din reservation", og alle andre får 404, samme svar som når der ikke er nogen reservation | A01 (IDOR) |
| RV17 | Kun navnet | Svaret indeholder navn og dato, ikke e-mail, bruger-id eller andet | A01 / A02 |

**Tilføjet efter sikkerhedsgennemgangen (Alaa, 2026-09-30):** RV14-RV17 løser fundene W2 og W4.

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | Reservere i en anden brugers navn | RV1, RV2 |
| **T**ampering | Reservere en forespørgsel, sin egen annonce eller en allerede reserveret annonce med Postman | RV3, RV4, RV5 (reglerne ligger i Domain, ikke kun i Web) |
| **R**epudiation | "Jeg har ikke reserveret den" | `ReservedById` og `CreatedAtUtc` gemmes på reservationen, neutral logning (RV12) |
| **I**nformation disclosure | Se, hvem der har reserveret | Navnet på den, der reserverede, vises ikke til andre (kommer kun til ejeren senere) |
| **D**enial of service | Én bruger reserverer alle annoncer, så ingen andre kan få dem | RV8 (højst 3 aktive), RV9 (rate limiting) |
| **E**levation of privilege | CSRF, der reserverer i offerets navn | RV11 |

**Race condition (RV6)** hører under Tampering: to anmodninger ændrer samme data samtidig.

**Kendte begrænsninger (forslag):**
- En reservation kan ikke fortrydes, før "Annullér" er bygget.
- Grænsen på 3 kan omgås med flere konti. Det kræver e-mailbekræftelse i drift (den er slået fra i Development).

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):**
  - Domain: `Reservation.Create` sætter annonce, bruger, tid og status `Active`. Den afviser egen annonce,
    forespørgsler, ikke-aktive annoncer og ugyldigt bruger-id.
  - Application: handleren bruger brugeren fra argumentet, giver "ikke fundet", "ikke tilladt" og "allerede reserveret",
    tjekker grænsen på 3 og gemmer intet ved fejl.
- **Manuelt mod den kørende app:** RV1-RV13, og **RV6 med to samtidige kald**.
- Til sidst AI-sikkerhedsgennemgang (`reserver-annonce-sikkerhed.md`), afprøvet mod appen.

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation og beslutningerne.
2. Domain: `Reservation`, `ReservationStatus`, med tests. (Færdig: `Domain/Reservations/`, 9 tests i
   `ReservationTests`, 124 i alt)
3. Application: `IReservationRepository`, handler og resultat, med tests. (Færdig: `Application/Reservations/` med
   `IReservationRepository`, `ListingAlreadyReservedException`, `ReserveListingResult` og
   `ReserveListingCommandHandler`. `ListingDetails` fik `IsReserved`. 14 nye tests, 138 i alt)
4. Infrastructure: tabel, konfiguration med filtreret unikt indeks, repository og migration. (Færdig:
   `Infrastructure/Reservations/` med `ReservationConfiguration` og `ReservationRepository`, `DbSet`, migration
   `AddReservations`, `AddReservationInfrastructure` (kaldt fra API'et), "Gives væk" udelader reserverede annoncer, og
   `UserRepository.DeleteAsync` sletter brugerens egne reservationer først. Kørt mod den lokale database 2026-09-29:
   en anden aktiv reservation på samme annonce blev afvist af `IX_Reservations_ListingId_Active` (RV5, RV6), mens en
   med anden status var tilladt. Den reserverede annonce forsvandt fra "Gives væk", og detaljerne viste
   `isReserved: true` uden oplysning om, hvem der reserverede (RV7). **Fund:** "Slet konto" (`UserManager.DeleteAsync`)
   fejler nu for en bruger med reservationer, fordi fremmednøglen ikke kan have cascade. **Rettet før API-laget** på
   Alaas ønske: `DeletePersonalData.razor` bruger `IUserRepository.DeleteAsync`, som sletter reservationer, profil og
   konto samlet. Afprøvet: en testbruger med en reservation blev slettet helt (konto, profil og reservation), og
   annoncen blev bevaret. **DI-kobling rettet:** `AddListingInfrastructure` registrerer selv `IReservationRepository`
   med `TryAdd`, og `ListingInfrastructureTests` (2 tests) låser det. 140 tests i alt)
5. API: `POST /api/listings/{id}/reservation`. (Færdig: `API/Reservations/ReservationsController.cs` og politikken
   `reserve` i `Program.cs`. Afprøvet 2026-09-30 med testbrugere og tokens signeret med nøglen fra user secrets, alt
   slettet bagefter: uden token 401 (RV1). Reservation gav 200, og et falsk `reservedById` i JSON blev ignoreret (RV2).
   Anden bruger på samme annonce 409 (RV5), ejeren på sin egen 400 (RV4), forespørgsel 400 (RV3), id 999999, 0 og -1
   404 (RV10), fjerde aktive reservation 400 (RV8), 21. forsøg på en time 429 (RV9), og reserverede annoncer var væk
   fra "Gives væk" (RV7). **RV6:** 10 brugere på samme annonce på samme tid, to runder: hver gang præcis 1 × 200 og
   resten 409, og kun 1 aktiv reservation i databasen. API-loggen viste 20 `DbUpdateException` fra det unikke indeks,
   så det var databasen, der stoppede de fleste, ikke kun handlerens tjek. En tredje runde var ugyldig, fordi testen
   oprettede over 20 brugere i minuttet og ramte registreringens egen rate limit)
6. Web: knap, besked og mærke. (Færdig: `Web/Reservations/ReservationApiClient.cs`, knappen, beskederne og mærket
   "Reserveret" i `ListingDetailsPage.razor`, og "Log ind for at reservere" med `ReturnUrl` for anonyme. Afprøvet
   2026-09-30 gennem Web med testbrugere, slettet bagefter: uden login ingen knap, men et login-link, der efter login
   sender tilbage til annoncen (RV1). Uden antiforgery 400 og intet gemt (RV11). Med knappen: "Du har reserveret denne
   annonce.", mærket "Reserveret" og ingen knap bagefter, gemt med den rigtige bruger (RV2, RV13). En anonym ser
   "Reserveret", men ikke hvem der reserverede, og annoncen er væk fra "Gives væk", mens en ledig annonce stadig er der
   (RV7). Ejeren på sin egen annonce fik "Du kan ikke reservere din egen annonce." (RV4), og en forespørgsel har ingen
   knap (RV3))
7. Afprøvning (også samtidighed) og AI-sikkerhedsgennemgang. (Færdig, se `reserver-annonce-sikkerhed.md`)
8. Oversigt pr. fag. (Færdig, se `reserver-annonce-valgfag.md`)

## Beslutninger (Alaa, 2026-09-29)
1. `Reservation` er sin egen entitet med sin egen mappe i alle lag.
2. Højst 3 aktive reservationer pr. bruger.
3. Reserverede annoncer forsvinder fra "Gives væk", men kan ses på detaljesiden med "Reserveret".
4. Kun reservation i denne feature. "Annullér" og "Markér som afhentet" kommer som de næste to.
5. Højst 20 reservationsforsøg i timen pr. bruger.
