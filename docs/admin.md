# Admin: specifikation

**Status:** GODKENDT af Alaa (2026-10-28), inklusive de ni beslutninger nederst (alle som anbefalet). Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `admin-valgfag.md`.

## Baggrund
Alle features indtil nu er bygget til almindelige brugere. Alaa opdagede, at ingen har tænkt på, hvordan en admin logger
ind, eller hvad en admin må. I dag kan en upassende annonce eller en bruger, der misbruger siden, kun fjernes direkte i
databasen. Identitys tabeller til roller (`AspNetRoles`, `AspNetUserRoles`) findes fra skabelonen, men bruges ikke.

## Modellering: admin er en rolle, ikke en entitet
- **Brugeren kommer først.** Admin er en bruger, der *har* rollen "Admin". Der laves ingen klasse `Admin`, og ingen
  arv fra `User`. En rolle kan gives og fjernes, uden at brugeren skifter identitet (composition over inheritance).
- **Domænemodel:** Bruger 0..* —— 0..* Rolle. **Use case-diagram:** aktøren Admin arver fra aktøren Bruger og har
  de ekstra use cases "Se alle opslag", "Fjern opslag", "Se brugere" og "Slet bruger".
- **Klassediagram:** `ApplicationUser` —— `IdentityRole` gennem `AspNetUserRoles` (Infrastructure). Domænets `User`
  kender ikke rollen.

## Sådan bliver man admin
**Hvem bestemmer:** systemets ejer (Alaa), uden for appen i konfigurationen. Appen har ingen side, knap eller API til
roller. Listen i konfigurationen er den eneste sandhed om, hvem der er admin.

**Hvor listen står:** `Admin:UserIds` i user secrets under udvikling og i miljøvariabler eller Azure Key Vault i
produktion. Listen ligger uden for koden og kommer aldrig i git. Kun den yderste ring (`Program.cs` i Web, composition
root) læser den og giver den videre til Infrastructure. Infrastructure, Application og Domain ved ikke, hvor den kommer
fra.

**Hvorfor kontoens id og ikke e-mailen (rettet efter fund Q1):** appen bekræfter ikke e-mails. Med en liste af
e-mails kunne den, der først oprettede en konto med en e-mail fra listen, blive admin. Kontoens id (`IdentityUserId`)
er tilfældigt og kan ikke genskabes af en anden, heller ikke hvis den rigtige konto slettes.

**Den første admin (intet "høne og æg"-problem):** den første admin laves af ejeren, ikke af en anden admin.
1. Opret en almindelig konto på oprettelsessiden, fx `admin@delmedhjertet.dk`.
2. Find kontoens id i databasen: `SELECT Id FROM AspNetUsers WHERE Email = 'admin@delmedhjertet.dk'`.
3. Stop appen.
4. `dotnet user-secrets set "Admin:UserIds:0" "<id>"` i Web-projektets mappe (`:1` for den næste).
5. Start appen. Kontoen er nu admin.

**Hvad sker ved hver opstart (synkronisering):**
1. Findes rollen "Admin" ikke, oprettes den (kun første gang).
2. Hver konto på listen, der findes, får rollen. Findes kontoen ikke, sker der ingenting.
3. Hver konto, der har rollen, men ikke står på listen, mister den. Sådan fjernes en admin.
4. Er listen tom eller mangler, er der ingen admins, og siden virker som før.

**Kan admin lave andre admins?** Nej, med vilje. Ellers kunne en angriber med en stjålet admin-konto gøre sin egen konto
til admin og beholde adgangen, selvom den stjålne konto lukkes (persistence).

## Formål (brugerhistorier)
- Som admin vil jeg **logge ind på den samme login-side** som alle andre og derefter se en admin-side.
- Som admin vil jeg **se alle opslag** (annoncer og forespørgsler), så jeg kan finde upassende indhold.
- Som admin vil jeg **fjerne et upassende opslag**.
- Som admin vil jeg **se brugerne og slette en bruger**, der misbruger siden.
- Som bruger vil jeg være sikker på, at **ingen kan gøre sig selv til admin**.

## Afgrænsning
**Med:** rollen "Admin", tildeling ved opstart, admin-side i Web med to punkter (**Opslag** og **Brugere**), fjern
opslag og slet bruger.

**Ikke med (bevidst):** blokering af brugere (midlertidig udelukkelse), anmeldelser fra brugere ("Anmeld annonce"),
statistik, redigering af andres opslag, en side til at give eller fjerne roller, og to-trins-login (2FA, fravalgt ved
Login, se G-fundene). Kan komme senere.

## Løsning i lagene

| Lag | Hvad | Mappe |
|---|---|---|
| **Domain** | `ListingStatus.Removed = 2` og `Listing.Remove()`. `CancelledBy.Admin = 3`, så en aktiv reservation på et fjernet opslag kan annulleres. Ingen ny entitet og intet om roller | `Listings`, `Reservations` (findes) |
| **Application** | `IUserRoles` (interface: `IsAdminAsync(identityUserId)`). Use cases hos den entitet, de arbejder på: `ListAllListingsQueryHandler` og `RemoveListingCommandHandler` (Listings), `ListUsersQueryHandler` og `DeleteUserCommandHandler` (Users). Hver handler tjekker selv rollen | `Listings`, `Users` (findes) |
| **Infrastructure** | Rollen "Admin" i Identity. `IdentityUserRoles` implementerer `IUserRoles` med `UserManager`. `AdminRoleSync` synkroniserer rollen ved opstart ud fra den liste med konto-id'er, den får givet (se "Sådan bliver man admin"). Repository-metoder til admin-listerne | `Users`, `Listings` (findes) |
| **Web, `Program.cs`** | Læser `Admin:UserIds` fra konfigurationen og kalder `AdminRoleSync` ved opstart. Det eneste sted, listen læses | Composition root (findes) |
| **API** | `[Authorize(Policy = "admin")]` på hele klassen, så intet endpoint kan glemmes. Tokenet fra Web får en `role`-claim, når brugeren er admin | **`Admin`** (ny) |
| **Web** | `/admin` (Opslag) og `/admin/brugere`. Menupunktet "Admin" vises kun for admin. **Det er pynt, ikke sikkerhed** | **`Components/Pages/Admin`** (ny) |

**Hvorfor rollen tjekkes to steder (API og Application):** defense in depth. API'et er den første dør. Handleren
tjekker rollen friskt i databasen, ligesom handlerne i dag selv tjekker ejerskab (fx ved Annullér reservation). Glemmer
nogen `[Authorize]` på et nyt endpoint, stopper handleren det alligevel. Og fjernes rollen, virker det med det samme og
ikke først, når tokenet udløber.

**Hvorfor `IUserRoles` ligger i Application:** Dependency Inversion. Application siger, hvad den har brug for, og
Infrastructure siger hvordan. Pilene peger stadig indad, og Application kender ikke Identity.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| AD1 | Samme login | Admin logger ind på `/Account/Login`. Der findes ingen særskilt admin-login | A07 |
| AD2 | Ingen kan gøre sig selv til admin | Hverken oprettelse, Min side eller API'et kan give en rolle. Et falsk `role`-felt i JSON eller formular ændrer intet. Rollen gives kun ved opstart ud fra listen i konfigurationen. Admin kan heller ikke give rollen til andre | A01 (privilege escalation) |
| AD3 | Kun admin kommer ind | Uden login: Web sender til login, API giver 401. Almindelig bruger: Web viser "Ingen adgang", API giver 403 | A01 |
| AD4 | Handleren tjekker selv | Hver admin-handler afviser en bruger uden rollen, også hvis den kaldes direkte (test med fake `IUserRoles`) | A01 (defense in depth) |
| AD5 | Fjernet rolle virker med det samme | Fjernes rollen i databasen, afvises næste admin-handling, selvom tokenet stadig er gyldigt | A01 |
| AD6 | Se alle opslag | Annoncer og forespørgsler, nyeste først, 20 pr. side, med titel, type, by, ejerens navn og status | Funktion |
| AD7 | Fjern opslag | Opslaget får status "Fjernet" og vises ikke længere nogen steder (lister, detaljer, Mine opslag viser "Fjernet af admin"). En aktiv reservation annulleres med `CancelledBy.Admin`. Et afhentet opslag kan også fjernes | Funktion |
| AD8 | Se brugere | Navn, e-mail og antal opslag, 20 pr. side. Ingen adgangskoder, hashes eller sikkerhedsstempler | A01 / A02 (dataminimering) |
| AD9 | Slet bruger | Bruger `IUserRepository.DeleteAsync` (som Slet konto). Bagefter er konto, profil, opslag og reservationer væk, og brugerens cookie virker højst 5 minutter mere (sikkerhedsstemplet) | A01 / GDPR art. 17 |
| AD10 | Admin kan ikke slette sig selv eller en anden admin | Giver en dansk fejl, og intet slettes. Så kan man ikke ved et uheld fjerne den sidste admin | A04 |
| AD11 | Bekræftelse | "Fjern" og "Slet" kræver et ekstra klik på "Ja, fjern" / "Ja, slet" | Brugbarhed |
| AD12 | Revisionslog | Hver admin-handling logges med admins bruger-id, handling, opslags- eller bruger-id og tid. Ingen navne, e-mails eller indhold | A09 |
| AD13 | Kortere session for admin | En admin-cookie, der er ældre end 1 time, sendes til login, når admin-siden åbnes | A07 |
| AD14 | Anti-CSRF | "Fjern" og "Slet" afvises uden antiforgery-token | A01 |
| AD15 | Rate limiting | API: højst 100 admin-handlinger i timen pr. admin. Web: admin-formularerne deler grænsen på 10 i minuttet pr. IP | A04 |
| AD16 | Dansk | Alle admin-sider og beskeder er på dansk | Brugbarhed |
| AD17 | Listen bestemmer alt | Efter opstart har præcis de eksisterende konti på `Admin:UserIds` rollen. Fjernes et id fra listen, har kontoen ikke rollen efter næste opstart. Tom liste giver ingen admins. Rollen oprettes, hvis den mangler | A01 |
| AD18 | Listen ligger uden for koden | `Admin:UserIds` står ikke i `appsettings.json` eller i git, og læses kun i Web's `Program.cs` | A05 |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | En stjålet admin-cookie bruges | AD13 (højst 1 time), lockout fra Login, stempel-tjek hvert 5. minut |
| **T**ampering | Sende `role: "Admin"` ved oprettelse eller i Min side | AD2: ingen kode læser en rolle fra brugeren |
| **T**ampering | En stjålet admin-konto gør angriberens egen konto til admin (persistence) | AD2: admin kan ikke give roller. AD17: kun listen i konfigurationen tæller |
| **R**epudiation | "Jeg har ikke slettet den bruger" | AD12 revisionslog med admins id |
| **I**nformation disclosure | Admin-listen sender hashes eller sikkerhedsstempler ud, eller en almindelig bruger ser admin-listen | AD8 (dataminimering), AD3 |
| **D**enial of service | En stjålet admin-konto sletter alt på kort tid | AD15, AD11, AD10 |
| **E**levation of privilege | En almindelig bruger kalder `/api/admin/...` direkte, eller et nyt endpoint mangler `[Authorize]` | AD3, AD4 (handleren tjekker selv), politikken på hele klassen |

**Kendte begrænsninger (forslag):**
- Ingen 2FA for admin. Bør med til produktion.
- Fjernede opslag ligger stadig i databasen. Automatisk sletning hører til Y1 (6 måneder).
- Revisionsloggen er appens almindelige log og ikke en egen tabel. Den kan slettes af den, der har adgang til serveren.

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):** `Listing.Remove()` (status, kan ikke fjernes to gange),
  `RemoveListingCommandHandler` (kun admin, aktiv reservation annulleres med `CancelledBy.Admin`, ukendt opslag),
  `DeleteUserCommandHandler` (kun admin, ikke sig selv, ikke en anden admin, ukendt bruger), `ListAllListingsQueryHandler`
  og `ListUsersQueryHandler` (kun admin, felter), og feltlås på `AdminUserSummary` (ingen hash eller stempel).
  Konfiguration: `AdminRoleSync` (rollen oprettes, hvis den mangler; konti på listen får rollen; konti uden for listen
  mister den; ukendte id'er ignoreres med en advarsel; tom liste giver ingen admins).
- **Manuelt mod den kørende app, gennem Web:** AD1-AD16 med testbrugere, der slettes bagefter. Alaas egne data røres ikke.
- Til sidst AI-sikkerhedsgennemgang (`admin-sikkerhed.md`).

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation og beslutningerne.
2. Domain: `ListingStatus.Removed`, `Listing.Remove()`, `CancelledBy.Admin`, med tests. (Færdig 2026-10-28:
   `Listing.Remove()` afviser at fjerne to gange, og `Reservation.CancelByAdmin(nowUtc)` virker kun på aktive
   reservationer og kræver UTC. Ingen af dem tager et bruger-id eller kender roller. Alle eksisterende steder, der viser
   eller reserverer opslag, kræver i forvejen `ListingStatus.Active`, så et fjernet opslag forsvinder uden flere
   ændringer. 7 nye tests, 212 i alt)
3. Application: `IUserRoles` og de fire handlere, med tests. (Færdig 2026-10-28: i `Users/` `IUserRoles`,
   `IAdminUserQueries`, `AdminUserSummary`, `ListUsersQueryHandler`, `DeleteUserCommandHandler` og `DeleteUserResult`.
   I `Listings/` `IAdminListingQueries`, `AdminListingSummary`, `ListAllListingsQueryHandler`,
   `RemoveListingCommandHandler` og `RemoveListingResult`. Admin-listerne har egne små interfaces i stedet for nye
   metoder i repositories (ISP), så de eksisterende fakes ikke skulle ændres. Hver handler tjekker rollen først, så en
   almindelig bruger ikke kan se, om et id findes. `MyListingStatus.Removed`, så Mine opslag kan vise "Fjernet af
   admin". 29 nye tests, 241 i alt. En test fejlede første gang på grund af forkerte testdata (21 i stedet for 41
   opslag til side 2), ikke koden)
4. Infrastructure: `IdentityUserRoles`, `AdminRoleSync`, repository-metoder. Migration kun hvis EF kræver det
   (læses før den køres). (Færdig 2026-10-28: `AddRoles<IdentityRole>()` i Identity. I `Users/` `Roles` (navnet
   "Admin" ét sted), `IdentityUserRoles` (spørger databasen hver gang, AD5), `AdminRolePlan` (ren regel: hvem skal
   have og miste rollen), `AdminRoleSync` (opretter rollen, giver og fjerner den, nyt sikkerhedsstempel til den, der
   mister den, logger kun antal og id'er) og `AdminUserQueries` (navn, e-mail, antal opslag og rolle i én
   forespørgsel, aldrig hash eller stempel). I `Listings/` `AdminListingQueries` (ejerens navn og status i én
   forespørgsel, ingen N+1). Ingen migration: "No changes have been made to the model", fordi rolletabellerne fandtes
   fra skabelonen. 8 nye tests, 249 i alt. Forespørgslerne mod SQL Server afprøves i API-laget, hvor de kan kaldes)
5. API: `Admin`-controllere, politikken `admin`, `role`-claim i tokenet, rate limiting. (Færdig 2026-10-28:
   `API/Admin/AdminListingsController.cs` (`GET /api/admin/listings`, `POST /api/admin/listings/{id}/remove`) og
   `API/Admin/AdminUsersController.cs` (`GET /api/admin/users`, `DELETE /api/admin/users/{id}`), begge med politik og
   rate limiting på hele klassen. Politikken `admin` kræver `role: Admin` i tokenet (`RoleClaimType = "role"`).
   Rate limiting `admin` (100 i timen pr. admin). Revisionslog med admins id og opslags- eller bruger-id, og en advarsel
   ved forsøg uden rollen. At Web sætter `role` i tokenet, bygges i Web-laget. Afprøvet 2026-10-28 mod LocalDB med
   API'et på en testport og en midlertidig signeringsnøgle (ikke de rigtige user secrets), testbrugere på
   `@admintest.local`, som blev slettet bagefter sammen med rollen, testen oprettede. Alaas data blev ikke rørt: uden
   token 401, almindelig bruger 403, og **en almindelig bruger med falsk `role: Admin` i tokenet 403** på liste, fjern og
   slet, fordi handleren spørger databasen (AD3, AD4). Admin uden claim 403. Opslagslisten viste titel, status og
   ejerens navn, brugerlisten kun `id, name, email, listingCount, isAdmin` og intet hash eller stempel (AD6, AD8).
   `page=0` gav side 1, `page=abc` gav 400. Fjern med aktiv reservation: reservationen fik `CancelledBy = 3`. Fjern af
   et afhentet opslag: reservationen stod uændret. Fjernede opslag gav 404 på detaljer, var væk fra listen, kunne ikke
   reserveres og viste status 4 i Bentes Mine opslag. Fjern igen og ukendt id gav 404 (AD7). Slet sig selv og en anden
   admin gav 409 med dansk besked, ukendt 404, og slet Carl fjernede konto, profil og begge reservationer (AD9, AD10).
   Rollen fjernet i databasen med samme gyldige token gav 403 (AD5). 101 kald gav 100 × 200 og 1 × 429 (AD15).
   Revisionsloggen havde de rigtige linjer og ingen e-mails (AD12). To testuheld: et SQL-kald i testen manglede
   `QUOTED_IDENTIFIER` (filtreret indeks), og testen læste `id` i stedet for `listingId` fra svaret. Begge i
   testværktøjet, ikke i appen)
6. Web: `Admin:Emails` læses i `Program.cs` og synkroniseres ved opstart, admin-siderne, menupunktet, kortere session
   og bekræftelse. (Færdig 2026-10-28: `Program.cs` læser `Admin:Emails` og kalder `AdminRoleSync` ved opstart.
   `ApiTokenIssuer.CreateToken(id, isAdmin)` sætter `role`. Ny mappe `Web/Admin` med `AdminApiClient` og `AdminSession`
   (login-tidspunktet gemmes i cookien ved login, fordi `IssuedUtc` nulstilles ved hvert stempel-tjek. Stempel-tjekket
   kører stadig først. Grænsen kan sættes lavere med `Admin:MaxSessionMinutes`, men aldrig over 60). Ny mappe
   `Components/Pages/Admin` med `_Imports.razor` (kræver rollen for hele mappen), `AdminNav`, `AdminListings` (`/admin`)
   og `AdminUsers` (`/admin/brugere`) med bekræftelse og formularer, der altid tegnes (W9). Menupunktet "Admin" kun for
   admins, "Fjernet af admin" på Mine opslag, en dansk "Ingen adgang"-side, og admin-formularerne deler Web's kvote på
   10 i minuttet med Min side. Afprøvet 2026-10-28 gennem Web på testporte med en midlertidig signeringsnøgle og listen
   som miljøvariabler, testbrugere på `@admintest.local`, som blev slettet bagefter sammen med rollen. Alaas data blev
   ikke rørt. Synkronisering: rollen blev oprettet, to admins fik den, og én e-mail uden konto blev talt uden at blive
   logget (AD17). Anonym `/admin` gav login, Bente gav "Ingen adgang" på begge sider, og Bente så ikke menupunktet (AD3).
   Admin så tabellen med status, et script i titlen blev vist som tekst, og `page=abc` gav side 1. "Fjern" viste
   bekræftelse, uden antiforgery gav 400, "Ja, fjern" fjernede og annullerede reservationen (`CancelledBy = 3`), og
   dobbeltklik gav en venlig besked (AD7, AD11, AD14). Bente så "Fjernet af admin", og detaljesiden gav 404. Brugere:
   ingen "Slet" ved admins, en forfalsket POST for at slette en admin eller sig selv gav dansk besked, "Ja, slet" slettede
   Carl med reservationer, og Bentes POST gav "Ingen adgang" (AD8-AD10). 12 admin-POST i minuttet gav 429 med dansk
   besked efter den delte kvote (AD15). Efter genstart uden admin2 på listen mistede admin2 rollen. Den gamle cookie
   åbnede siden, indtil stempel-tjekket kommer, men API'et afviste hentningen (AD4, AD5, AD17). Med en grænse på 1
   minut var admin logget ud efter 75 sekunder, mens Bente stadig var logget ind (AD13). Ingen e-mails i loggene (AD12))
7. Afprøvning og AI-sikkerhedsgennemgang. (Færdig 2026-10-28, se `admin-sikkerhed.md`. Alaa besluttede at rette Q1,
   Q3 og Q4 og acceptere resten. Rettet samme dag: listen hedder nu `Admin:UserIds` og indeholder konto-id'er
   (`AdminRoleSync` bruger `FindByIdAsync`), et id uden konto giver en advarsel i loggen, og "Slet konto" under Min
   side afviser admins med en dansk besked, før adgangskoden tjekkes. Afprøvet gennem Web: en angribers konto med en
   e-mail på den gamle liste `Admin:Emails` fik ingen rolle, admin1 med sit id fik den, det ukendte id gav en
   advarsel, og admin1 så ingen "Slet"-knap. En forfalsket POST med den rigtige adgangskode slettede intet og talte
   ikke i lockout. En almindelig bruger kunne stadig slette sin konto)
8. Oversigt pr. fag. (Færdig 2026-10-28, se `admin-valgfag.md`. Alaa afprøvede admin-siderne med sine egne data i
   ALAADM og kontoen `al44@al44.dk`)

## Beslutninger (Alaa, 2026-10-28, alle som anbefalet. Beslutning 2 og 5 ændret efter Q1 og Q3)
1. **Indhold:** se alle opslag, fjern opslag, se brugere, slet bruger. Resten venter.
2. **Sådan bliver man admin:** en liste med konto-id'er i konfigurationen (`Admin:UserIds`, user secrets under udvikling). Oprindeligt e-mails, ændret til id'er efter fund Q1.
   Listen bestemmer alt ved hver opstart: på listen giver rollen, ikke på listen fjerner den. Ingen side, knap eller API
   til roller, og admin kan ikke lave andre admins.
3. **Hvilken konto:** en ny konto kun til admin, ikke en af Alaas almindelige konti.
4. **Fjern = blød sletning:** opslaget får status "Fjernet" i stedet for at blive slettet, så der er spor af, hvad admin
   gjorde. En aktiv reservation annulleres.
5. **Admin kan ikke slette sig selv eller andre admins** gennem admin-siden (AD10), og heller ikke sig selv gennem
   "Slet konto" på Min side (Q3).
6. **Kortere session:** admin sendes til login efter 1 time (AD13). Almindelige brugere beholder 8 timer.
7. **Rate limiting:** 100 admin-handlinger i timen pr. admin i API'et.
8. **Rollen tjekkes friskt i databasen** i hver handler (AD4, AD5), ud over `[Authorize]` i API'et.
9. **Listen læses i Web's `Program.cs`**, fordi admin logger ind i Web. API'et læser den ikke, men får rollen gennem
   tokenet og tjekker den i databasen gennem handlerne.
