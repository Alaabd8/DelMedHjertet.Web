# Min side: specifikation

**Status:** GODKENDT af Alaa (2026-09-30), inklusive de fem beslutninger nederst (alle som anbefalet). Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `min-side-valgfag.md`.

## Baggrund
"Min side" findes allerede, men er Microsofts engelske Identity-skabelon (`/Account/Manage`), som aldrig er bygget som en
feature. Efter Brugeroprettelse blev den skåret ned til Profil (med et telefonnummerfelt), Adgangskode og Slet konto.
"Slet konto" blev ændret i Reservér annonce, så den bruger `IUserRepository.DeleteAsync`.

## Formål (brugerhistorier)
- Som bruger vil jeg **se og rette mit navn**, fordi det vises på mine annoncer.
- Som bruger vil jeg **skifte min adgangskode**.
- Som bruger vil jeg **slette min konto** og mine data (retten til at blive glemt, GDPR art. 17).
- Som ejer vil jeg **se mine opslag og deres status**: ledig, reserveret af hvem, eller givet til hvem (løser fundet
  **Y2**).

## Afgrænsning
**Med:** Min side på dansk med fire punkter: **Profil**, **Mine opslag**, **Adgangskode** og **Slet konto**.

**Ikke med (bevidst):** telefonnummer (skabelonens felt fjernes, dataminimering), skift af e-mail (kræver en rigtig
mailafsender), "Mine reservationer" (det, jeg selv har reserveret, se beslutning 2), redigering og sletning af opslag,
og automatisk sletning efter 6 måneder (egen feature, Y1).

## Løsning i lagene

| Del | Hvor | Hvorfor |
|---|---|---|
| **Profil: vis navn og e-mail** | Web viser e-mail fra login-cookien og navnet fra `GET /api/me` | Navnet ligger i profilen (Domain), e-mail i Identity |
| **Profil: ret navn** | `PUT /api/me/name` → `UpdateNameCommandHandler` (Application/Users) → `User.ChangeName` + `IUserRepository.UpdateAsync` | `ChangeName` og `UpdateAsync` findes allerede og har aldrig været brugt. Reglerne (1-100 tegn) står i Domain |
| **Adgangskode** | Web (Identity), ligesom Login | Adgangskoden hører til Identity-kontoen og cookien i Web (beslutning fra Login) |
| **Slet konto** | Web, med `IUserRepository.DeleteAsync` (findes) | Sletter reservationer, profil, konto og via cascade også brugerens opslag |
| **Mine opslag** | `GET /api/me/listings` → `ListMyListingsQueryHandler` (Application/Listings) | Viser egne annoncer og forespørgsler med reservationsstatus og navnet på den, der har reserveret eller fået tingen |
| **"Reservér" på egen annonce** | `ListingDetails` hentes med token, når man er logget ind, og får `IsMine` | Løser forvirringen fra W8 uden at sende ejerens id ud (beslutning 3) |

**Hvorfor `/api/me/...` og ikke `/api/users/{id}/...`:** Adressen indeholder intet bruger-id. Brugeren kommer altid fra
tokenet. Så kan man ikke prøve med en andens id (IDOR er umulig, fordi der ikke er noget id at ændre).

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| MS1 | Kræver login | Alle sider under Min side sender til login uden login. API'ets `/api/me/...` giver 401 uden token | A01 / A07 |
| MS2 | Dansk og enkel | Menuen på Min side har kun Profil, Mine opslag, Adgangskode og Slet konto, alt på dansk | Brugbarhed |
| MS3 | Profil viser navn og e-mail | Ingen telefonnummerfelt. Ingen andre persondata | A01 (dataminimering) |
| MS4 | Ret navn | 1-100 tegn efter trim (samme regel som ved oprettelse, `User.ChangeName`). For langt eller tomt giver en dansk fejl, og intet gemmes | A03 / A04 |
| MS5 | Kun eget navn | `PUT /api/me/name` har intet bruger-id. Profilen findes ud fra tokenet | A01 (IDOR) |
| MS6 | Skift adgangskode | Kræver den nuværende adgangskode. Den nye skal følge `PasswordRules` (8-128 tegn, stort, lille, tal). Dansk besked ved fejl | A07 |
| MS7 | Andre sessioner logges ud | Efter skift af adgangskode er andre browsere logget ud senest ved næste stempel-tjek (sikkerhedsstemplet, som ved G5). Den nuværende forbliver logget ind | A07 |
| MS8 | Slet konto | Kræver adgangskode. Advarer om, at opslag og reservationer også slettes. Bagefter er konto, profil, opslag og reservationer væk, og brugeren er logget ud | A01 / GDPR art. 17 |
| MS9 | Mine opslag | Viser egne annoncer og forespørgsler, nyeste først, med status "Ledig", "Reserveret af {navn}" eller "Givet til {navn}" og et link til hver | Funktion (løser Y2) |
| MS10 | Kun egne opslag | `GET /api/me/listings` bruger kun tokenet. En anden brugers opslag kommer aldrig med | A01 |
| MS11 | Ingen "Reservér" på egen annonce | På detaljesiden ser ejeren ikke "Reservér". Ejerens id sendes stadig ikke ud til andre (S2) | Brugbarhed / A01 |
| MS12 | Anti-CSRF | Alle formularer (navn, adgangskode, slet) afvises uden antiforgery-token | A01 |
| MS13 | Rate limiting | Højst 10 forsøg i minuttet pr. IP på formularerne under Min side, så nuværende adgangskode ikke kan gættes via "Skift adgangskode" | A04 / A07 |
| MS14 | Neutral logning | Ingen adgangskoder, e-mails eller navne i loggen, kun bruger-id | A09 |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | En stjålet cookie bruges til at skifte adgangskoden | MS6 (kræver nuværende adgangskode), MS13 |
| **T**ampering | Ændre en andens navn eller se en andens opslag ved at ændre et id | MS5, MS10: der er intet id i adressen |
| **R**epudiation | "Jeg har ikke slettet min konto" | MS8 kræver adgangskode, neutral logning af sletning (MS14) |
| **I**nformation disclosure | Unødvendige persondata (telefonnummer), lækage af ejerens id | MS3, MS11 |
| **D**enial of service | Gætte den nuværende adgangskode mange gange | MS13 |
| **E**levation of privilege | CSRF, der sletter offerets konto eller skifter adgangskode | MS12, og sletning kræver adgangskode |

**Kendte begrænsninger (forslag):**
- Skift af e-mail er ikke med (kræver mailafsender).
- "Mine reservationer" er ikke med (beslutning 2).
- Mine opslag viser de nyeste 50. Flere kræver sidevisning senere.

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):** `UpdateNameCommandHandler` (gyldigt navn gemmes, ugyldigt afvises og
  gemmes ikke, ukendt bruger), `ListMyListingsQueryHandler` (kun egne, status og navn korrekt), og at `/api/me` ikke tager
  et id (feltlås på kommandoen).
- **Manuelt mod den kørende app, gennem Web:** MS1-MS14.
- Til sidst AI-sikkerhedsgennemgang (`min-side-sikkerhed.md`).

## Rækkefølge (ét lag ad gangen, Domain ændres ikke)
1. Godkend denne specifikation og beslutningerne.
2. Application: `UpdateNameCommandHandler` (Users), `ListMyListingsQueryHandler` og `IsMine` (Listings), med tests.
   (Færdig: i `Users/` `UpdateNameCommand`, `UpdateNameResult`, `UpdateNameCommandHandler`, `MyProfile` og
   `GetMyProfileQueryHandler`. I `Listings/` `MyListingSummary`, `ListMyListingsQueryHandler`, `GetByOwnerAsync` og
   `IsMine` på `ListingDetails`. I `Reservations/` `GetCurrentForListingAsync`. Repository-metoderne kaster "Bygges i
   lag 2" i Infrastructure, så løsningen kan bygge. 19 nye tests, 205 i alt. Feltlåsen på `ListingDetails` fangede det
   nye felt og blev bevidst opdateret)
3. Infrastructure: `GetByOwnerAsync` i `IListingRepository` og hentning af reservationsstatus. (Færdig:
   `ListingRepository.GetByOwnerAsync` (egne opslag, nyeste først, bruger indekset på `OwnerId`) og
   `ReservationRepository.GetCurrentForListingAsync` (aktiv eller afhentet), begge `AsNoTracking`. Ingen migration:
   "No changes have been made to the model". Kontrolleret med samme betingelser direkte i databasen 2026-09-30: Abbas'
   opslag er Cykel (forespørgsel), Glas (reserveret af Diaa) og Kop (ledig), nyeste først)
4. API: `GET /api/me`, `PUT /api/me/name`, `GET /api/me/listings` og detaljer med `IsMine`. (Færdig:
   `API/Users/MeController.cs`, `API/Listings/MyListingsController.cs`, `IsMine` fra tokenet i `ListingsController.Get`,
   og politikken `account` (20 i timen pr. bruger). Afprøvet 2026-09-30 med testbrugere, slettet bagefter, og Alaas
   data bevaret: uden token 401 (MS1). Navnet blev trimmet og gemt, og et falsk `identityUserId` i JSON ændrede ikke en
   anden bruger (MS4, MS5). Tomt og 101 tegn gav 400 (MS4). Der findes ingen adresse med bruger-id (`/api/me/1` og
   `/api/users/1` gav 404). Mine opslag viste ledig, reserveret af Bente, givet til Bente og en forespørgsel, med kun
   7 felter, og en anden bruger så ingen af dem (MS9, MS10). `isMine` var kun sand for ejeren, og et ugyldigt token
   på den åbne side gav bare `isMine: false` (MS11). 21 navneændringer gav 20 × 200 og 1 × 429 (MS13))
5. Web: Min side på dansk med de fire punkter, rate limiting, og ingen "Reservér" på egen annonce. (Færdig:
   `MeApiClient`, `ListingApiClient.GetMineAsync` og token på detaljer, `ManageLayout` og `ManageNavMenu` på dansk,
   `Index.razor` (profil uden telefonnummer), ny `MineOpslag.razor`, `ChangePassword.razor` med `PasswordRules` og
   uden den slettede SetPassword-side, `DeletePersonalData.razor` på dansk med advarsel, og rate limiting
   `account:{ip}` i Web. Afprøvet 2026-09-30 gennem Web med testbrugere, slettet bagefter, og Alaas data bevaret:
   uden login 302 til login (MS1). Menuen har de fire punkter, og ingen engelske rester på de fire sider (MS2).
   Profilen viser e-mail og navn og intet telefonfelt (MS3). Navn ændret, uden antiforgery 400 (MS4, MS12). Mine
   opslag viser "Ledig", "Reserveret af Bente Berg", "Givet til Bente Berg" og "Søges", og ikke andres opslag (MS9,
   MS10). Ingen "Reservér" på egen annonce, men stadig på andres (MS11). Forkert nuværende adgangskode giver en dansk
   besked. Efter skift virker kun den nye adgangskode, og denne browser er stadig logget ind (MS6, MS7). Slet konto
   advarer om opslag og reservationer, afviser forkert adgangskode, og sletter konto, opslag og reservationer og logger
   ud. Ejerens reserverede annonce blev ledig igen (MS8). Rate limiting gav 429 efter omkring 10 POST i minuttet (MS13).
   MS7 for **andre** browsere er ikke afprøvet, fordi sikkerhedsstemplet først tjekkes efter 30 minutter)
6. Afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `min-side-sikkerhed.md`. Alaa har afprøvet siderne)
7. Oversigt pr. fag. (Færdig, se `min-side-valgfag.md`)

**Tilføjet undervejs på Alaas ønske:** menuen på Min side er grøn som resten af sitet, og det halvfærdige felt "Find
ting nær dig" er fjernet fra forsiden sammen med dets CSS.

## Beslutninger (Alaa, 2026-09-30)
1. Indhold: Profil (vis og ret navn), Mine opslag, Adgangskode og Slet konto. Telefonnummeret fjernes.
2. "Mine reservationer" venter til en senere feature.
3. "Reservér" skjules på egen annonce (MS11).
4. Rate limiting: 10 forsøg i minuttet pr. IP på Min side-formularerne.
5. Mine opslag viser de nyeste 50, uden sidevisning.
