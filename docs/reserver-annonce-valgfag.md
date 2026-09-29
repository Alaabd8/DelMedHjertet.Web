# Reservér annonce og de tre valgfag

Oversigt over, hvor featuren Reservér annonce bruger de tre valgfag. Kravene står i
[reserver-annonce.md](reserver-annonce.md), og fundene i [reserver-annonce-sikkerhed.md](reserver-annonce-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Specifikation og trusselsmodel først**, med 13 krav (RV1-RV13) og fem beslutninger, godkendt før der blev skrevet
  kode.
- **Specifikationen blev ændret af en designbeslutning:** Alaa ønskede, at hver entitet har sin egen mappe i alle lag.
  Det førte til en ny entitet (`Reservation`) i stedet for felter på `Listing`, og samtidighedsløsningen blev ændret
  fra versionsnummer til et filtreret unikt indeks. Begge versioner er begrundet i specifikationen.
- **Tests fra kravene:** 9 Domain-tests (`ReservationTests`), Application-tests i `ReserveListingTests`,
  `GetReservationTests` og `GetListingTests`, og 2 konfigurationstests (`ListingInfrastructureTests`). I alt 151 tests.
- **Specifikationen voksede kontrolleret:** Efter sikkerhedsgennemgangen bad Alaa om at rette W2 og W4. De blev skrevet
  ind som krav RV14-RV17, før de blev bygget, så også rettelserne er specifikationsdrevne.
- **Lag for lag i alle fem lag**, med resultatet af afprøvningen skrevet ind i specifikationen efter hvert lag.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Kun indloggede, bruger fra tokenet | RV1, RV2 | A01 / A07 |
| Regler i Domain: kun annoncer, ikke egen, kun aktive | RV3, RV4 | A01 / A04 |
| Én aktiv reservation pr. annonce, garanteret af et filtreret unikt indeks, også ved samtidige kald | RV5, RV6 | A04 |
| Højst 3 aktive reservationer pr. bruger | RV8 | A04 |
| Rate limiting pr. bruger, også mislykkede forsøg tæller | RV9 | A04 |
| Samme svar for ukendt og ugyldigt id | RV10 | A01 / A05 |
| Anti-CSRF på knappen | RV11 | A01 |
| Neutral logning | RV12 | A09 |
| Hvem der reserverede, sendes ikke ud til andre | RV7 | A01 / A02 |
| Kun ejeren og den, der reserverede, kan se navnet, alle andre får samme 404 (ingen IDOR) | RV15, RV16 | A01 |
| Kun navn og dato, ingen e-mail eller id, låst af en test | RV17 | A01 / A02 |
| Sletning af en bruger rydder reservationer op (dataintegritet og retten til at blive glemt) | Rettelse | A08 |

**Kendte begrænsninger:** En reservation kan ikke fortrydes endnu (W1), og grænsen på 3 kan omgås med flere konti
(W3). W2 og W4 er rettet.

## Fag 1: AI som din digitale sikkerhedspartner
- **AI identificerede race condition som den centrale trussel** og planlagde en afprøvning med samtidige kald fra
  starten.
- **AI gjorde sin egen test hårdere**, da den første ikke kunne vise, hvilken forsvarslinje der virkede. Med 10
  samtidige brugere viste loggen, at databasens indeks stoppede de fleste.
- **AI fandt en fejl uden for featuren:** "Slet konto" blev ødelagt af den nye fremmednøgle. Den blev fundet ved at
  afprøve sletning, ikke kun reservation, og rettet på Alaas ønske, før featuren gik videre.
- **AI fandt en fejl i sin egen rettelse (W9):** W2 virkede i API'et, men ikke i Web, fordi Blazor ikke kunne finde
  formularen ved andet klik. Det blev kun opdaget, fordi rettelsen blev afprøvet som en rigtig bruger i browseren.
- **AI var ærlig om uheld:** `--no-build` for anden gang, en ugyldig testrunde og en skjult DI-afhængighed. Alle står i
  dokumentationen, og der er en fast huskeregel mod at gentage `--no-build`.
- **Menneskelig vurdering (Alaa):** valgte feature, besluttede "én entitet, én mappe i alle lag", godkendte de fem
  beslutninger, spurgte selv, om der var fejl eller uheld, før vi gik videre, og bad om, at de blev rettet.

## Åbne punkter
1. ~~Afgør W2.~~ W2 og W4 er rettet (RV14-RV17), og W9 blev fundet og rettet undervejs.
2. Udfyld "Menneskelig vurdering" i `reserver-annonce-sikkerhed.md` (og i de tidligere features).
3. Næste feature: **Annullér reservation** (W1), derefter **Markér som afhentet**.
