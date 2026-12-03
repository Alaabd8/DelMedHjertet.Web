# Redigér og slet egne opslag: specifikation

**Status:** GODKENDT af Alaa (2026-11-29), inklusive alle fem beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `rediger-slet-annonce-valgfag.md`.

## Formål (brugerhistorie)
- Som **ejer** vil jeg **rette** min annonce eller forespørgsel, hvis jeg har skrevet forkert, fx titel, by eller
  beskrivelse.
- Som **ejer** vil jeg **slette** mit opslag, når jeg ikke længere vil give tingen væk eller ikke søger den mere.

Løser en begrænsning, der er nævnt i `opret-annonce.md` og `min-side.md` ("redigering og sletning … kommer som egne
features bagefter"). I dag kan kun admin fjerne et opslag, og en bruger kan kun komme af med sine opslag ved at slette
hele kontoen.

## Kort fortalt (til eksamen)
Ejeren får to knapper på sit eget opslag: **Redigér** og **Slet**. Det vigtigste sikkerhedskrav er, at **kun ejeren**
kan gøre det, også hvis nogen kalder API'et direkte med et andet id. Det er OWASP A01 (Broken Access Control). Ejeren
findes altid ud fra login, aldrig ud fra det, der sendes med. En anden bruger får samme svar, som hvis opslaget ikke
fandtes (404), så man ikke kan gætte sig til andres opslag.

## Afgrænsning
**Med:** knapperne "Redigér" og "Slet" på detaljesiden, kun for ejeren. En side `/annoncer/{id}/rediger` med de
nuværende værdier udfyldt. En bekræftelse før sletning. Gælder både annoncer og forespørgsler (beslutning 1).

**Ikke med (bevidst):** ændring af typen (annonce ↔ forespørgsel), billeder, historik over ændringer, besked til den,
der har reserveret, og fortryd efter sletning.

## Løsning i lagene (hver i mappen `Listings/`)

| Lag | Ændring |
|---|---|
| Domain | `Listing.Edit(title, description, category, city)`. Bruger de samme regler som konstruktøren (titel 3-100, beskrivelse højst 2000, gyldig kategori, by 2-60). Kun et aktivt opslag kan rettes. Ejer, type, status og oprettelsestidspunkt kan ikke ændres. Sletning kræver ingen ny kode i Domain |
| Application | `EditListingCommandHandler` og `DeleteListingCommandHandler` med hvert sit resultat. Brugeren findes ud fra tokenet, og handleren tjekker selv, at brugeren er ejer. Valideringen deles med Opret, så reglerne kun står ét sted |
| Infrastructure | Ingen migration og ingen nye kolonner. `ListingRepository.UpdateAsync` og `DeleteAsync` findes allerede. Reservationer på opslaget slettes af databasen (cascade), når opslaget slettes |
| API | `PUT /api/listings/{id}` (ret) og `DELETE /api/listings/{id}` (slet), begge med `[Authorize]` og rate limiting. Svar 200, 400, 401, 404, 409 eller 429 |
| Web | Knapperne på detaljesiden, siden "Redigér", bekræftelse før sletning, antiforgery på formularerne og en besked bagefter. `ListingApiClient` får `EditAsync` og `DeleteAsync` |

**Hvorfor ingen ny side til at hente opslaget:** `GET /api/listings/{id}` sender allerede titel, beskrivelse,
kategori, by og `IsMine`. Redigér-siden bruger det til at udfylde formularen.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| RS1 | Kun brugere, der er logget ind | `PUT` og `DELETE` uden token giver 401. Uden login vises ingen knapper | A01 / A07 |
| RS2 | Kun ejeren | En anden bruger får 404 på `PUT` og `DELETE`, præcis samme svar som for et opslag, der ikke findes (ingen IDOR). Det gælder også admin, der har sin egen "Fjern opslag" | A01 |
| RS3 | Ejer og type kan ikke ændres | Ejeren læses fra tokenet. Kommandoen har kun titel, beskrivelse, kategori og by, så `ownerId`, `type` eller `status` i JSON har ingen virkning | A01 / A08 |
| RS4 | Samme regler som Opret | Titel 3-100, beskrivelse højst 2000, gyldig kategori, by 2-60. Fejl giver 400 med danske beskeder ved felterne. Domain tjekker reglerne igen | A03 / A04 |
| RS5 | Kun et ledigt opslag kan rettes | Er opslaget reserveret eller afhentet, giver `PUT` 409: "Opslaget er reserveret eller givet væk og kan ikke rettes." (beslutning 3) | A04 |
| RS6 | Rettelsen gemmes | Lister og detaljeside viser de nye værdier. Oprettelsestidspunktet er uændret, så opslaget ikke springer op øverst i listen | Funktion |
| RS7 | Slet fjerner opslaget | Bagefter giver detaljesiden 404, og opslaget er væk fra "Gives væk", "Søges" og "Mine opslag" (beslutning 2) | Funktion |
| RS8 | Slet virker altid for ejeren | Et reserveret eller afhentet opslag kan også slettes. Reservationer på opslaget slettes med (beslutning 4) | Funktion / GDPR |
| RS9 | Fjernet af admin er låst | Et opslag, som admin har fjernet, giver 404 på både `PUT` og `DELETE`, så ejeren ikke kan skjule eller ændre det, admin har grebet ind over | A01 / A09 |
| RS10 | Bekræftelse før sletning | Første tryk på "Slet" viser "Vil du slette … ? Det kan ikke fortrydes." og knappen "Ja, slet". Først andet tryk sletter | Brugbarhed |
| RS11 | Anti-CSRF | Formularerne sender antiforgery-token. Uden token: 400 | A01 |
| RS12 | Rate limiting | Højst 30 rettelser og sletninger i timen pr. bruger tilsammen (beslutning 5). Nr. 31 giver 429 | A04 |
| RS13 | Neutral logning | Loggen har opslags-id, bruger-id og handlingen (rettet eller slettet). Ingen titel, beskrivelse eller e-mail | A09 |
| RS14 | Ugyldigt id | Id 0, -1 og 999999 giver 404 | A04 |
| RS15 | Begrænset størrelse | `PUT` større end 32 KB afvises, ligesom ved Opret | A04 |
| RS16 | Dansk og tydelig side | Knapperne "Redigér" og "Slet", overskriften "Redigér annonce" eller "Redigér forespørgsel", beskederne "Opslaget er rettet." og "Opslaget er slettet." | Brugbarhed |

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **S**poofing | Rette eller slette i en andens navn | RS1, ejeren kommer fra tokenet |
| **T**ampering | Rette en andens opslag med Postman ved at skifte id'et (IDOR), eller sende `ownerId` eller `type` med | RS2, RS3. Reglerne ligger også i Domain (`Edit`) |
| **T**ampering | "Lokkemad": ændre tingen, efter at nogen har reserveret den | RS5 |
| **R**epudiation | "Jeg har ikke slettet det" | RS13 |
| **I**nformation disclosure | Finde ud af, hvilke id'er der findes, ved at prøve `PUT` eller `DELETE` | RS2, RS14: samme 404 for "findes ikke" og "ikke dit" |
| **D**enial of service | Rette eller slette i en løkke, eller sende meget store forespørgsler | RS12, RS15 |
| **E**levation of privilege | CSRF, der sletter offerets opslag. Ejer skjuler et opslag, som admin har fjernet | RS11, RS9 |

**Kendte begrænsninger (forslag):**
- Den, der har reserveret, får ingen besked, når opslaget slettes. Reservationen forsvinder bare (samme som i dag, når
  en ejer sletter sin konto).
- To faner, der retter samme opslag, giver "sidste gemte vinder". Det er ufarligt, fordi det er ejerens egne data.
- En reservation og en rettelse i præcis samme øjeblik: rettelsen kan blive gemt lige efter reservationen. Meget
  sjældent, fordi ejeren normalt ikke retter, mens andre reserverer.
- En reservation og en sletning i præcis samme øjeblik: fundet som K2 og rettet. Reservationen får "Annoncen
  findes ikke" (404). Se `rediger-slet-annonce-sikkerhed.md`.

## Test og kontrol
- **Automatiske tests (xUnit):** `Listing.Edit` (gyldige og ugyldige værdier, fjernet opslag, ejer og type uændret).
  Handlerne med fakes: ejer retter og sletter, anden bruger får NotFound, fjernet opslag giver NotFound, reserveret
  opslag giver Locked ved rettelse, valideringsfejl.
- **Mod den kørende app (Postman/curl og browser):** RS1 (401), RS2 (anden brugers token giver 404), RS3 (`ownerId`
  i JSON ignoreres), RS4 (tom titel giver 400), RS5 (reserveret giver 409), RS7 og RS8 (slet, derefter 404), RS9,
  RS11 (uden token 400), RS12 (31. kald giver 429), RS14. Kun testbrugere på `@admintest.local`, som slettes bagefter.
  Alaas egne data røres ikke.

## Rækkefølge (ét lag ad gangen)
1. **Domain:** `Listing.Edit` og tests. Stop.
2. **Application:** de to handlere, resultaterne og den fælles validering, med tests. Stop.
3. **Infrastructure:** kontrol af cascade og at `DeleteAsync` virker. Ingen migration forventes. Stop.
4. **API:** de to endpoints og rate limiting-politikken. Afprøvning med Postman eller curl. Stop.
5. **Web:** knapper, redigér-side og bekræftelse. Afprøvning i browseren. Stop.
6. **AI-sikkerhedsgennemgang** i `rediger-slet-annonce-sikkerhed.md` og **valgfag-oversigt** i
   `rediger-slet-annonce-valgfag.md`.

## Beslutninger (til Alaa)

| # | Spørgsmål | Mit forslag | Hvorfor |
|---|---|---|---|
| 1 | Gælder det både annoncer og forespørgsler? | **Ja, begge** | De er samme entitet (`Listing`) med samme handler og detaljeside. Ellers skal reglerne laves to gange (som i Q7) |
| 2 | Skal "Slet" slette rigtigt eller kun skjule (som admin)? | **Slette rigtigt** | Det er brugerens egne data (GDPR art. 17, retten til at blive glemt). Admin skjuler, fordi der skal være spor af en indgriben. Når ejeren selv sletter, er der ingen grund til at gemme data. `DeleteAsync` findes allerede |
| 3 | Må man rette et opslag, der er reserveret eller afhentet? | **Nej** | Den, der har reserveret, har sagt ja til tingen, som den var beskrevet. Ejeren kan frigive reservationen og derefter rette |
| 4 | Må man slette et opslag, der er reserveret eller afhentet? | **Ja** | Ejeren skal altid kunne fjerne sine egne data. Reservationerne slettes med |
| 5 | Rate limiting | **Ny politik `edit-listing`: 30 i timen pr. bruger**, delt mellem rettelse og sletning | Følger mønsteret fra de andre politikker. Ikke delt med Opret, så rettelser ikke spiser af kvoten på 10 nye opslag |
