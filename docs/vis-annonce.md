# Vis annonce: specifikation

**Status:** GODKENDT af Alaa (2026-09-28). Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `vis-annonce-valgfag.md`.

## Formål
Alle kan åbne én annonce og se, hvad der gives væk, hvor og hvornår den blev oprettet.

## Afgrænsning
**Med:** siden `/annoncer/{id}` med titel, beskrivelse, kategori, by, oprettelsesdato og ejerens navn.
Bekræftelsen efter "Opret annonce" får et link til den nye annonce.

**Ikke med (bevidst):** listen over annoncer ("Gives væk"), søgning og filtrering på by og kategori, redigering,
sletning, reservation og kontakt til ejeren. De kommer som egne features bagefter.

## Løsning i lagene
Flow: Blazor-side → `ListingApiClient` (Web) → `GET /api/listings/{id}` (API) → `GetListingQueryHandler`
(Application) → `IListingRepository` og `IUserRepository` → database.

| Lag | Ansvar |
|---|---|
| Domain | Ingen ændringer. `Listing` og `ListingStatus` findes. |
| Application | `ListingDetails` (kun de felter, siden må vise) og `GetListingQueryHandler`, som henter annoncen og ejerens navn. Returnerer "ikke fundet", hvis annoncen ikke findes eller ikke er aktiv. |
| Infrastructure | Ingen ændringer. `GetByIdAsync` findes allerede i begge repositories (derfor valgte vi fire ens metoder). |
| API | `GET /api/listings/{id:int}` med `[AllowAnonymous]`. Svarer 200 med `ListingDetails` eller 404. |
| Web | Siden `/annoncer/{id:int}` uden login. `ListingApiClient.GetAsync` kalder API'et uden token. |

**Hvorfor en `ListingDetails` og ikke selve `Listing`:** API'et skal kun sende det, siden viser. `OwnerId`, ejerens
`IdentityUserId` og e-mail sendes aldrig ud (dataminimering). Det holder også Domain-klassen fri for hensyn til, hvad
en side vil vise (lav kobling).

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| S1 | Alle kan se en aktiv annonce | `/annoncer/{id}` virker uden login og viser titel, beskrivelse, kategori (dansk), by, dato og ejerens navn | Funktion |
| S2 | Kun de nødvendige data sendes ud | Svaret fra `GET /api/listings/{id}` indeholder ikke ejerens ID, `IdentityUserId`, e-mail eller andre persondata end navnet | A01 / A02 |
| S3 | Ukendt annonce giver "ikke fundet" | Et id, der ikke findes, giver 404 i API'et og den danske 404-side "Siden findes ikke" (status 404) i Web. (Ændret efter N1) | A05 |
| S4 | Kun aktive annoncer vises | En annonce med en anden status end "Aktiv" behandles som ikke fundet (samme svar som S3). Gælder, når reservation tilføjer flere statusser | A01 |
| S5 | Ugyldigt id afvises | `/annoncer/abc`, `/annoncer/0` og `/annoncer/-1` giver "ikke fundet", ikke en fejlside med detaljer | A03 / A05 |
| S6 | Brugerens tekst vises som tekst (V5) | `<script>alert(1)</script>` i titel eller beskrivelse vises som tekst. Ingen `MarkupString`. Linjeskift i beskrivelsen vises med CSS, ikke ved at lave HTML | A03 |
| S7 | Ingen interne fejl vises | En databasefejl giver en generel dansk besked, ingen exception-tekst | A05 / A09 |
| S8 | Dansk og enkel side | Overskrift = titlen, derefter kategori, by og dato, beskrivelsen, og "Oprettet af {navn}" | Brugbarhed |
| S9 | Link efter oprettelse | Bekræftelsen på `/annoncer/opret` får et link "Se annoncen" til `/annoncer/{id}` | Brugbarhed |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar (krav) |
|---|---|---|
| **S**poofing | Ikke relevant: siden er offentlig, og der ændres intet | - |
| **T**ampering | Ikke relevant: kun læsning (GET) | - |
| **R**epudiation | Ikke relevant: ingen handling at nægte | - |
| **I**nformation disclosure | API'et sender ejerens ID eller e-mail med. Fejltekst med tabelnavne | S2, S7 |
| **D**enial of service | Mange kald for at hente alle annoncer | Kendt begrænsning (se nedenfor) |
| **E**levation of privilege | Script i en annonce kører i en anden brugers browser (stored XSS). Se en skjult annonce ved at gætte dens id | S4, S5, S6 |

**Kendte begrænsninger (forslag):**
- Id'erne er fortløbende tal (1, 2, 3 ...), så man kan hente alle aktive annoncer ved at tælle op. Det er acceptabelt,
  fordi aktive annoncer er offentlige. Skjulte annoncer beskyttes af S4, ikke af, at id'et er svært at gætte.
- Der er ingen rate limiting på visning. Det kan komme med listen ("Gives væk"), hvor behovet er større.
- Ejerens navn er offentligt på annoncen. Det bør nævnes, når brugeren opretter konto (senere).

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):** `GetListingQueryHandler` returnerer detaljer med ejerens navn,
  returnerer "ikke fundet" for ukendt id og for id ≤ 0, og `ListingDetails` har ingen felter med ejer-ID eller e-mail.
  (Test for S4 kommer, når der findes flere statusser.)
- **Manuelt mod den kørende app:** S1, S2 (se API-svaret), S3, S5, S6 (opret en annonce med `<script>`), S7, S8, S9.
- Til sidst AI-sikkerhedsgennemgang (`vis-annonce-sikkerhed.md`), afprøvet mod appen.

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation.
2. Application: `ListingDetails` og `GetListingQueryHandler`, med tests. (Færdig, se `GetListingTests`, 6 tests)
3. API: `GET /api/listings/{id:int}`. (Færdig. Afprøvet mod det kørende API 2026-09-28 uden token: annonce 1 gav
   JSON med kun id, titel, beskrivelse, kategori, by, dato og ejerens navn (S1, S2). Id 999999, 0, -1 og `abc` gav
   alle 404 (S3, S5))
4. Web: `ListingApiClient.GetAsync`, siden `/annoncer/{id}` og linket efter oprettelse. (Færdig: `ListingLookup`,
   `ListingDetailsPage.razor`, CSS og "Se annoncen" i `CreateListing.razor`. Afprøvet 2026-09-28 uden login:
   annonce 1 vises med dansk kategori og dato og "Oprettet af" (S1, S8). En testannonce med `<script>alert(1)</script>`
   som titel og `<b>fed</b>` i beskrivelsen blev vist som tekst og ikke som HTML (S6), og blev slettet bagefter.
   Id 999999, 0 og -1 viste først "Annoncen findes ikke" med status 200. Efter rettelsen af N1 giver de og `abc` den
   danske 404-side med status 404 (S3, S5). Med API'et slukket viste siden
   "Annoncen kunne ikke hentes lige nu" uden teknisk tekst (S7). S9 afprøvet af Alaa i browseren: "Se annoncen" vises efter oprettelse)
5. Manuel afprøvning og AI-sikkerhedsgennemgang.
6. Oversigt pr. fag i `vis-annonce-valgfag.md`.

(Domain og Infrastructure ændres ikke, så de springes over. Jeg laver ikke kode i dem for at have noget at vise.)

## Beslutninger (Alaa, 2026-09-28)
1. Ejerens **navn** vises på annoncen (kun navnet, jf. S2).
2. Siden er **offentlig** og kræver ikke login.
3. Adressen er `/annoncer/{id}`.
