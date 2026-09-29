# Annullér reservation: specifikation

**Status:** GODKENDT af Alaa (2026-09-30), inklusive alle fire beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `annuller-reservation-valgfag.md`.

## Formål (brugerhistorie)
- Som **den, der har reserveret**, vil jeg annullere min reservation, hvis jeg fortryder.
- Som **ejer** vil jeg annullere en reservation på min annonce, fx hvis nogen har reserveret for sjov eller ikke kommer,
  så andre kan få tingen.

Løser fundet **W1** fra Reservér annonce ("en reservation kan ikke fortrydes").

## Afgrænsning
**Med:** knapper på detaljesiden: "Annullér min reservation" for den, der reserverede, og "Frigiv annoncen" for ejeren.
Annoncen bliver ledig igen med det samme.

**Ikke med (bevidst):** notifikationer (den anden part opdager det, når siden åbnes), begrundelse for annulleringen,
"Markér som afhentet" (næste feature) og en side med historik.

## Løsning i lagene (hver i mappen `Reservations/`)

| Lag | Ændring |
|---|---|
| Domain | `ReservationStatus.Cancelled = 2`. Ny `enum CancelledBy { Reserver = 1, Owner = 2 }`. `Reservation` får `CancelledAtUtc`, `CancelledBy` og `Cancel(userId, listingOwnerId, nowUtc)`, som kun virker for en aktiv reservation og kun for den, der reserverede, eller ejeren. |
| Application | `CancelReservationCommandHandler` og `CancelReservationResult`. Finder brugeren fra tokenet, annoncen og den aktive reservation, kalder `Cancel` og gemmer med `UpdateAsync`. `ReservationDetails` får `IsOwner`, så siden ved, hvilken knap der skal vises. |
| Infrastructure | To nye kolonner (`CancelledAtUtc`, `CancelledBy`), begge tomme for aktive reservationer. Migration. Ingen ny fremmednøgle (se nedenfor). |
| API | `DELETE /api/listings/{id}/reservation` med `[Authorize]` og samme rate limiting som reservation. Svar 200 eller 404. |
| Web | Knapperne på detaljesiden, med antiforgery, og en besked bagefter. `ReservationApiClient.CancelAsync`. |

**Hvorfor `CancelledBy` er "Reserver" eller "Owner" og ikke et bruger-id:** Den, der annullerer, er altid én af de to.
En rolle fortæller præcis det samme som et id, men kræver ingen ny fremmednøgle. En ny fremmednøgle til brugere ville
igen kunne blokere "Slet konto", som vi oplevede med `ReservedById`.

**Reservationen slettes ikke.** Den får status `Cancelled`, så historikken er bevaret (hvem, hvornår). Det filtrerede
unikke indeks tæller kun aktive reservationer, så annoncen kan reserveres igen med det samme. Det var derfor, indekset
blev filtreret i sidste feature.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| AR1 | Kun brugere, der er logget ind | `DELETE` uden token giver 401. Uden login vises ingen knap | A01 / A07 |
| AR2 | Den, der reserverede, kan annullere | Reservationen får status `Cancelled`, `CancelledBy = Reserver` og tidspunktet | Funktion |
| AR3 | Ejeren kan annullere på sin egen annonce | Reservationen får status `Cancelled`, `CancelledBy = Owner` og tidspunktet | Funktion / A04 |
| AR4 | Alle andre kan ikke | En tredje bruger får 404, præcis samme svar som når der ingen aktiv reservation er (ingen IDOR) | A01 |
| AR5 | Annoncen er ledig igen | Efter annullering er annoncen tilbage på "Gives væk", uden mærket "Reserveret", og kan reserveres igen, også af samme person (beslutning 2) | Funktion |
| AR6 | Historik bevares | Rækken slettes ikke. Status, tidspunkt og rolle er gemt | A09 (Repudiation) |
| AR7 | Frigiver kvoten | En annulleret reservation tæller ikke med i grænsen på 3 aktive (RV8) | Funktion |
| AR8 | Intet at annullere | Uden aktiv reservation giver `DELETE` 404, og Web viser "Der er ingen aktiv reservation på annoncen." og ikke en fejlside (lærdom fra W9) | A05 |
| AR9 | Anti-CSRF | Knapperne sender en formular med antiforgery-token. Uden token: 400 | A01 |
| AR10 | Fælles rate limiting | Annullering og reservation deler kvoten på 20 forsøg i timen (beslutning 3), så man ikke kan reservere og annullere i en løkke | A04 |
| AR11 | Neutral logning | Loggen har annonce-id, bruger-id og rollen, intet andet | A09 |
| AR12 | Dansk og tydelig side | "Annullér min reservation" for den, der reserverede, "Frigiv annoncen" for ejeren, og beskeden "Reservationen er annulleret." bagefter | Brugbarhed |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | Annullere i en andens navn | AR1, brugeren kommer fra tokenet |
| **T**ampering | En fremmed annullerer en andens reservation med Postman (IDOR) | AR4. Reglen ligger også i Domain (`Cancel`) |
| **R**epudiation | "Jeg har ikke annulleret" | AR6: tidspunkt og rolle gemmes, AR11 |
| **I**nformation disclosure | Finde ud af, om en annonce har en reservation, ved at prøve at annullere | AR4: samme 404 for "ingen reservation" og "ikke din" |
| **D**enial of service | Reservere og annullere i en løkke, eller reservere for sjov og blokere en annonce | AR3 (ejeren kan frigive), AR10 |
| **E**levation of privilege | CSRF, der annullerer i offerets navn | AR9 |

**Kendte begrænsninger (forslag):**
- Ingen notifikation. Den anden part ser det først, når detaljesiden åbnes.
- Den, som ejeren har annulleret, må gerne reservere igen (beslutning 2). En drillepind kan derfor reservere igen, men
  kun 20 gange i timen, og ejeren kan frigive igen.
- To annulleringer på samme tid er ufarlige: begge sætter samme status. En annullering og en ny reservation på samme
  tid er også sikre, fordi det unikke indeks først tillader den nye, når annulleringen er gemt.

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):**
  - Domain: `Cancel` af den, der reserverede, og af ejeren sætter status, rolle og tid. En fremmed og en allerede
    annulleret reservation afvises.
  - Application: handleren giver 404 for en fremmed og for "ingen reservation" (samme udfald), gemmer ved succes og
    intet ved fejl.
- **Manuelt mod den kørende app:** AR1-AR12, inklusive at annoncen kan reserveres igen, og at kvoten frigives.
- Til sidst AI-sikkerhedsgennemgang (`annuller-reservation-sikkerhed.md`), afprøvet gennem Web som en rigtig bruger
  (lærdom fra W9).

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation.
2. Domain: `Cancelled`, `CancelledBy` og `Reservation.Cancel`, med tests. (Færdig: 6 nye tests i
   `ReservationTests`, 157 i alt)
3. Application: handler, resultat og `IsOwner`, med tests. (Færdig: `CancelReservationCommandHandler`,
   `CancelReservationResult`, `IsOwner` på `ReservationDetails`. 9 nye tests i `CancelReservationTests` og 2
   udvidede i `GetReservationTests`, 166 i alt)
4. Infrastructure: kolonner og migration. (Færdig: `CancelledAtUtc` med UTC-konvertering og `CancelledBy` i
   `ReservationConfiguration`, migration `AddReservationCancellation`. Migrationen blev læst før kørsel: begge
   kolonner må være tomme og har ingen standardværdi, og der er ingen ny fremmednøgle. Bygget før
   `database update` (huskeregel). Kørt mod den lokale database 2026-09-30: "No changes have been made to the model",
   stadig kun de to gamle fremmednøgler, en ny reservation har tomme felter, og efter annullering (status 2) kunne
   samme annonce reserveres igen, mens den annullerede række blev bevaret (AR5, AR6). Testdata slettet)
5. API: `DELETE /api/listings/{id}/reservation`. (Færdig: `Cancel` i `ReservationsController` med politikken
   `reserve`. Afprøvet 2026-09-30 med testbrugere og tokens, alt slettet bagefter: uden token 401 (AR1). En fremmed og
   "ingen reservation" gav **byte for byte samme** 404-svar (AR4, AR8). Den, der reserverede, fik 200 med rollen
   Reserver, og databasen viste status 2, rollen og tidspunktet (AR2, AR6). Et nyt forsøg gav 404 med den danske
   besked (AR8). Annoncen kom tilbage på "Gives væk" og kunne reserveres igen af samme person (AR5, beslutning 2).
   Ejeren frigav med rollen Owner (AR3), og historikken viste 2 rækker, 0 aktive, rollerne 1 og 2 (AR6). Med 3 aktive
   blev nr. 4 afvist, og efter én annullering blev den tilladt (AR7). 20 skiftevis reservationer og annulleringer gik
   igennem, og nr. 21 gav 429, så kvoten er fælles (AR10). En første testkørsel var ugyldig efter annulleringen, fordi
   testscriptet overskrev en variabel (`$l` og `$L` er den samme i PowerShell). Den del blev kørt igen)
6. Web: knapper og beskeder. (Færdig: `ReservationApiClient.CancelAsync`, og i `ListingDetailsPage.razor` en formular
   `cancel-reservation`, der altid tegnes for indloggede (lærdom fra W9), med "Annullér min reservation" eller
   "Frigiv annoncen". Afprøvet 2026-09-30 gennem Web med tre testbrugere, slettet bagefter: den, der reserverede, ser
   kun "Annullér min reservation", ejeren kun "Frigiv annoncen", fremmede og anonyme ingen knap (AR12). En fremmed, der
   sender formularen alligevel, får den venlige besked, og reservationen er stadig aktiv (AR4). Uden antiforgery 400
   (AR9). Annullering viser "Reservationen er annulleret.", mærket forsvinder, og "Reservér" kommer tilbage (AR2, AR5).
   **Dobbeltklik på annullér gav den venlige besked og ikke en rå fejlside** (AR8). Ejeren frigav, og databasen viste
   rollerne 1 og 2 (AR3, AR6). Annoncen var tilbage på "Gives væk" (AR5))
7. Afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `annuller-reservation-sikkerhed.md`)
8. Oversigt pr. fag. (Færdig, se `annuller-reservation-valgfag.md`)

## Beslutninger (Alaa, 2026-09-30)
1. Både ejeren og den, der reserverede, kan annullere.
2. Den, som ejeren har annulleret, **må gerne** reservere samme annonce igen (bekræftet).
3. Annullering deler rate limiting med reservation.
4. Adressen er `DELETE /api/listings/{id}/reservation`. Reservationen slettes ikke i databasen, men for den, der
   kalder, forsvinder den aktive reservation fra annoncen.
