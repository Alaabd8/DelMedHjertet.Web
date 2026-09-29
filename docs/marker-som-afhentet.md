# Markér som afhentet: specifikation

**Status:** GODKENDT af Alaa (2026-09-30), inklusive de seks beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `marker-som-afhentet-valgfag.md`.

## Formål (brugerhistorie)
Som **ejer** vil jeg markere, at den reserverede ting er hentet, så annoncen er afsluttet og ikke kan reserveres igen.

Fra MVP'en: "ejer markerer afhentet". Det afslutter reservationsflowet: reservér → (annullér) → afhentet.

## Afgrænsning
**Med:** knappen "Markér som afhentet" på detaljesiden for ejeren, når annoncen er reserveret. Bagefter står der
"Givet væk", annoncen er væk fra "Gives væk", og den kan ikke reserveres igen.

**Ikke med (bevidst):** at fortryde "afhentet", at den, der reserverede, kan markere, bedømmelser, notifikationer og en
side med "Mine opslag".

## Den store beslutning: hvordan ved vi, at en annonce er givet væk?

| | **A. Ud fra reservationen** (min anbefaling) | B. Ny status på `Listing` |
|---|---|---|
| Idé | Reservationen får status `PickedUp`. En annonce er givet væk, når den har en reservation med status `PickedUp` | `Listing` får status `GivenAway`, og reservationen får `PickedUp` |
| Kilde til sandheden | Én: reservationen. Samme princip som "reserveret" i Reservér annonce | To steder, der skal holdes ens |
| Gemmes | Én række | To rækker, der skal gemmes sammen |
| Detaljesiden | Kan stadig vises med "Givet væk" | `GetListingQueryHandler` viser kun aktive annoncer (S4), så siden ville give 404 |

**Anbefaling: A.** Det følger beslutningen fra Reservér annonce: én kilde til sandheden.

**Databasen beskytter også her:** Det filtrerede unikke indeks ændres fra `Status = Active` til
`Status IN (Active, PickedUp)`. Så kan en annonce, der er givet væk, **aldrig** få en ny reservation, heller ikke ved
en fejl i koden eller et direkte API-kald. Det er det samme indeks, bare med én status mere.

## Løsning i lagene (hver i mappen `Reservations/`)

| Lag | Ændring |
|---|---|
| Domain | `ReservationStatus.PickedUp = 3`. `Reservation` får `PickedUpAtUtc` og `MarkPickedUp(userId, listingOwnerId, nowUtc)`, som kun virker for en aktiv reservation og kun for ejeren. `Cancel` virker allerede kun på aktive, så en afhentet reservation kan ikke annulleres. |
| Application | `MarkPickedUpCommandHandler` og resultat (samme mønster som annullering). `IReservationRepository` får `HasPickedUpForListingAsync`. `ReserveListingCommandHandler` afviser en annonce, der er givet væk. `ListingDetails` får `IsGivenAway`. |
| Infrastructure | Kolonnen `PickedUpAtUtc`. Indeksets filter ændres til `Status IN (1, 3)`. "Gives væk" udelader annoncer med en aktiv **eller** afhentet reservation. Migration. |
| API | `POST /api/listings/{id}/reservation/pickup` med `[Authorize]` og samme rate limiting. Svar 200 eller 404. |
| Web | Knappen "Markér som afhentet" for ejeren, mærket "Givet væk", og ingen knapper bagefter. |

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| MA1 | Kun brugere, der er logget ind | Uden token 401. Uden login ingen knap | A01 / A07 |
| MA2 | Kun ejeren | Den, der reserverede, og en fremmed får 404, præcis samme svar som "ingen aktiv reservation" | A01 (IDOR) |
| MA3 | Kun en aktiv reservation | Uden aktiv reservation (ingen, annulleret eller allerede afhentet) giver 404 | A04 |
| MA4 | Afhentning gemmes | Reservationen får status `PickedUp` og tidspunktet. Rækken slettes ikke | A09 (Repudiation) |
| MA5 | Givet væk | Annoncen er væk fra "Gives væk", detaljesiden viser "Givet væk" for alle, og der er ingen knapper | Funktion |
| MA6 | Kan ikke reserveres igen | Reservation af en annonce, der er givet væk, giver 409 "Annoncen er givet væk". Databasens indeks afviser det også | A04 |
| MA7 | Kan ikke annulleres bagefter | "Annullér" og "Frigiv" på en afhentet reservation giver 404 | A04 |
| MA8 | Samtidighed | Ejeren trykker "afhentet", mens den, der reserverede, annullerer. Kun én lykkes (samtidighedstokenet på `Status` fra X1) | A04 |
| MA9 | Frigiver kvoten | En afhentet reservation tæller ikke i grænsen på 3 aktive | Funktion |
| MA10 | Anti-CSRF | Knappen sender en formular med antiforgery-token. Uden token 400 | A01 |
| MA11 | Rate limiting | Deler kvoten på 20 i timen med reservér og annullér | A04 |
| MA12 | Dobbeltklik | Andet klik giver en venlig besked, ikke en rå fejlside (lærdom fra W9) | Brugbarhed |
| MA13 | Neutral logning | Kun annonce-id og bruger-id | A09 |
| MA14 | Dansk side | "Markér som afhentet", "Tingen er markeret som afhentet." og mærket "Givet væk" | Brugbarhed |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | Markere i ejerens navn | MA1, brugeren fra tokenet |
| **T**ampering | Den, der reserverede, markerer selv "afhentet" for at låse annoncen. En fremmed afslutter andres annoncer | MA2, reglen også i Domain |
| **R**epudiation | "Jeg har aldrig hentet den" / "den blev aldrig hentet" | MA4: status og tid gemmes |
| **I**nformation disclosure | Finde ud af, om en annonce har en reservation, ved at prøve at markere | MA2: samme 404 |
| **D**enial of service | Genoplive en afsluttet annonce og reservere den igen | MA6: indekset dækker også `PickedUp` |
| **E**levation of privilege | CSRF, der afslutter ejerens annonce | MA10 |

**Opbevaring og sletning (GDPR, beslutning 6):** En annonce, der er givet væk, slettes ikke med det samme. Den og dens
reservationer er dokumentation for, hvem der gav hvad til hvem og hvornår (Repudiation). Men persondata må kun gemmes,
så længe der er brug for dem (GDPR art. 5, stk. 1, litra e, opbevaringsbegrænsning). Derfor er slettefristen **6
måneder** efter afhentning. Den automatiske oprydning bygges som en egen, senere feature. Indtil da er den en kendt
begrænsning.

**Kendte begrænsninger (forslag):**
- Den automatiske oprydning efter 6 måneder er ikke bygget endnu (beslutning 6).
- "Afhentet" kan ikke fortrydes. Trykker ejeren ved en fejl, skal annoncen oprettes igen.
- Ingen bekræftelse fra den, der reserverede. Ejeren alene afgør, at tingen er hentet.
- Ingen notifikation.

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):**
  - Domain: `MarkPickedUp` af ejeren sætter status og tid. Den, der reserverede, en fremmed og en ikke-aktiv reservation
    afvises. En afhentet reservation kan ikke annulleres.
  - Application: kun ejeren, samme 404 for alle andre, samtidighed giver 404, og reservation af en annonce, der er givet
    væk, afvises.
- **Manuelt mod den kørende app, også gennem Web:** MA1-MA14, inklusive indekset (MA6) og samtidighed (MA8).
- Til sidst AI-sikkerhedsgennemgang (`marker-som-afhentet-sikkerhed.md`).

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation og beslutningerne.
2. Domain: `PickedUp` og `MarkPickedUp`, med tests. (Færdig: 6 nye tests i `ReservationTests`, 173 i alt)
3. Application: handler, resultat, afvisning i reservation og `IsGivenAway`, med tests. (Færdig:
   `MarkPickedUpCommandHandler`, `MarkPickedUpResult`, `HasPickedUpForListingAsync` på `IReservationRepository`,
   `ReserveListingResult.GivenAway`, `IsGivenAway` på `ListingDetails`. 13 nye tests, 186 i alt.
   `ReservationRepository.HasPickedUpForListingAsync` kaster "Bygges i lag 3", så løsningen kan bygge)
4. Infrastructure: kolonne, nyt filter på indekset, liste og migration. (Færdig: `PickedUpAtUtc` med
   UTC-konvertering, indekset omdøbt til `IX_Reservations_ListingId_ActiveOrPickedUp` med filteret `[Status] IN (1, 3)`,
   `HasPickedUpForListingAsync`, og "Gives væk" udelader også annoncer, der er givet væk. Migration
   `AddReservationPickUp` læst før kørsel (kolonnen må være tom, ingen standardværdi, indekset kan kun laves, hvis ingen
   annonce allerede har to rækker med status 1 eller 3, og det havde ingen). Bygget før `database update`. Kørt
   2026-09-30: indekset findes med det nye filter, modellen passer, og Alaas reservation af "Glas" er bevaret. En ny
   aktiv reservation på en annonce, der er givet væk, blev afvist af databasen (MA6), mens en annulleret række var
   tilladt. Annoncen var væk fra "Gives væk", og detaljerne viste `isGivenAway: true` (MA5). Testdata slettet)
5. API: `POST /api/listings/{id}/reservation/pickup`. (Færdig: `MarkPickedUp` i `ReservationsController` med
   politikken `reserve`. Afprøvet 2026-09-30 med testbrugere og tokens, alt slettet bagefter, og Alaas reservation af
   "Glas" bevaret: uden token 401 (MA1). Den, der reserverede, en fremmed og ejeren uden reservation fik **præcis samme**
   404-svar (MA2, MA3). Ejeren fik 200, og databasen viste status 3 og tidspunktet (MA4). Et nyt forsøg gav 404 (MA12).
   Annullér bagefter gav 404 for både den, der reserverede, og ejeren (MA7). En ny reservation gav 409 "Annoncen er
   givet væk." (MA6). Annoncen var væk fra "Gives væk", og detaljerne viste `isGivenAway: true` (MA5). Den, der havde
   fået tingen, kunne reservere 3 nye, så den afhentede tæller ikke (MA9). **MA8:** ejeren markerede "afhentet",
   mens den, der reserverede, annullerede på samme tid. I 5 af 5 gyldige runder vandt præcis én, og status passede til
   vinderen. En sjette runde var ugyldig, fordi testen ramte grænsen på 10 nye annoncer i timen (A10))
6. Web: knap, mærke og beskeder. (Færdig: `ReservationApiClient.MarkPickedUpAsync`, og i `ListingDetailsPage.razor`
   formularen `mark-picked-up` (altid tegnet for indloggede, lærdom fra W9), mærket "Givet væk" og ingen knap
   "Reservér" eller login-link på en annonce, der er givet væk. Afprøvet 2026-09-30 gennem Web med tre testbrugere,
   slettet bagefter, og Alaas "Glas" bevaret: ejeren ser "Frigiv annoncen" og "Markér som afhentet", den, der
   reserverede, kun "Annullér min reservation", fremmede og anonyme ingen knapper. Den, der reserverede, der sender
   formularen alligevel, får den venlige besked, og intet ændres (MA2). Uden antiforgery 400 (MA10). Ejeren fik "Tingen
   er markeret som afhentet.", "Givet væk" og ingen knapper, og status blev 3 (MA4, MA5, MA14). Dobbeltklik gav den
   venlige besked og ingen rå fejlside (MA12). En fremmed, der sender reservér-formularen, får "Annoncen er givet
   væk." (MA6), og annoncen er væk fra "Gives væk" (MA5))
7. Afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `marker-som-afhentet-sikkerhed.md`)
8. Oversigt pr. fag. (Færdig, se `marker-som-afhentet-valgfag.md`)

## Beslutninger (Alaa, 2026-09-30)
1. Kun ejeren kan markere som afhentet.
2. A: "givet væk" afgøres af reservationen, og indekset udvides til også at dække `PickedUp`.
3. "Afhentet" kan ikke fortrydes.
4. Detaljesiden kan stadig ses med "Givet væk" for alle.
5. Adressen er `POST /api/listings/{id}/reservation/pickup`.
6. Annoncer, der er givet væk, slettes ikke med det samme, men gemmes i 6 måneder som dokumentation og slettes derefter
   automatisk (GDPR, opbevaringsbegrænsning). Oprydningen er en senere feature.
