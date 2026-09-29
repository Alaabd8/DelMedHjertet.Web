# Opret forespørgsel: specifikation

**Status:** GODKENDT af Alaa (2026-09-29), inklusive de fire beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `opret-foresporgsel-valgfag.md`.

## Formål (brugerhistorie)
Som bruger, der er logget ind, vil jeg **oprette en forespørgsel om en ting, jeg mangler**, så andre kan se, at jeg
søger den.

En forespørgsel er forsidens anden slags opslag: "ting, der **søges**", modsat annoncer med "ting, der **gives væk**".

## Afgrænsning
**Med:** formular på `/foresporgsler/opret` med titel, beskrivelse, kategori og by. Bekræftelse med "Se
forespørgslen". Detaljesiden viser, om opslaget gives væk eller søges. "Gives væk" viser kun annoncer, ikke
forespørgsler.

**Ikke med (bevidst):** listen under "Søges" (næste feature, ligesom Gives væk kom efter Opret annonce), redigering,
sletning, filtrering, billeder og kontakt mellem brugere.

## Den store beslutning: én type opslag eller to?

| | **A. Samme `Listing` med en type** (min anbefaling) | B. Ny, separat `Request`-entitet |
|---|---|---|
| Idé | `Listing` får `ListingType`: `Offer` (gives væk) eller `Wanted` (søges) | Egen klasse, tabel, repository, handler og side |
| Genbrug | Titel, beskrivelse, kategori, by, ejer, validering, repository, API, token, rate limiting og detaljeside genbruges | Næsten alt skal skrives igen |
| Kohæsion | Høj: begge er "opslag" med præcis samme felter og regler | Høj pr. klasse, men samme regler står to steder (DRY brydes) |
| Risiko | Et opslag af forkert type kan vises forkert. Løses af krav F6 og F7 | To næsten ens kodebaser, der kan komme ud af trit |
| Senere | Reservation må kun gælde `Offer`. Det tjekker handleren for reservation | Reservation hører naturligt kun til annoncer |

**Anbefaling: A.** Felterne og reglerne er de samme (A3-A7 i `opret-annonce.md`). Forskellen er kun, hvilken vej tingen
går. Det følger jeres mønster om ens kode og undgår at skrive valideringen to gange.

## Løsning i lagene (med A)

| Lag | Ændring |
|---|---|
| Domain | Ny `enum ListingType { Offer = 1, Wanted = 2 }` (starter ved 1, ligesom `ListingCategory`). `Listing` får `Type`, som sættes i konstruktøren og ikke kan ændres. |
| Application | `CreateListingCommandHandler` får typen som argument fra den side, der kalder, **ikke** fra kommandoen. `ListingDetails` får `Type`. `ListActiveListingsQueryHandler` beder kun om `Offer`. |
| Infrastructure | Kolonnen `Type`. Migration, hvor eksisterende annoncer får `Offer`. Indekset udvides til `(Type, Status, CreatedAtUtc)`. `GetActivePageAsync` får typen med. |
| API | `POST /api/requests` (forespørgsel) ved siden af `POST /api/listings` (annonce). Samme token, samme validering. `GET /api/listings/{id}` viser begge typer. |
| Web | `/foresporgsler/opret` (formular), bekræftelse, menulink "Opret forespørgsel", og detaljesiden viser "Gives væk" eller "Søges". |

**Hvorfor typen ikke er et felt i kommandoen:** Så kunne en klient sende `Offer` til forespørgsels-endpointet eller
omvendt. Typen bestemmes af, hvilket endpoint der kaldes (samme princip som ejer og status i A2, A7 og A8).

## Krav og acceptkriterier

Reglerne fra Opret annonce gælder uændret for forespørgsler: **A1-A17** (login, ejer fra token, titel 3-100, beskrivelse
0-2000, kategori, by 2-60, status og tid fra systemet, ingen mass assignment, anti-CSRF, tekst som tekst, validering på
serveren, neutral logning og token-krav). De nye krav er:

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| F1 | Bruger kan oprette en forespørgsel | Udfyldt formular på `/foresporgsler/opret` gemmer et opslag med typen "Søges" og viser "Se forespørgslen" | Funktion |
| F2 | Typen bestemmes af serveren | `POST /api/requests` gemmer altid `Wanted`, `POST /api/listings` altid `Offer`. Et felt `type` i forespørgslen ignoreres | A01 / A04 |
| F3 | Typen kan ikke ændres | `Listing.Type` har ingen offentlig setter. En ukendt type (fx 0 eller 99) afvises i Domain | A01 / A04 |
| F4 | Eksisterende annoncer bevares | Efter migrationen er alle nuværende opslag af typen `Offer` og vises stadig under "Gives væk" | Integritet |
| F5 | Detaljesiden viser typen | `/annoncer/{id}` viser "Gives væk" eller "Søges" | Brugbarhed |
| F6 | "Gives væk" viser kun annoncer | En forespørgsel vises aldrig under `/gives-vaek` | A01 (forkert data vist) |
| F7 | Samme rate limit | Annoncer og forespørgsler deler grænsen på 10 opslag i timen pr. bruger (A10) | A04 |
| F8 | Dansk og enkel side | Overskriften "Opret forespørgsel", felterne som ved Opret annonce, knappen "Opret forespørgsel" | Brugbarhed |

## Trusselsmodel (STRIDE)
Truslerne fra Opret annonce gælder også her (se `opret-annonce.md`). De nye:

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **T**ampering | Sende `"type": "Offer"` til forespørgsels-endpointet, eller ændre typen på et eksisterende opslag | F2, F3 |
| **I**nformation disclosure | En forespørgsel dukker op under "Gives væk" og vildleder brugere | F6 |
| **D**enial of service | Omgå grænsen ved at skifte mellem annoncer og forespørgsler | F7 (fælles kvote) |

**Kendte begrænsninger (forslag):** Adressen for detaljer er `/annoncer/{id}` for begge typer, selvom en forespørgsel
ikke er en annonce. Det er et bevidst kompromis for at genbruge én detaljeside.

## Test og kontrol
- **Automatisk (med fakes):** `Listing` gemmer typen og afviser ukendte typer, handleren bruger typen fra argumentet og
  ikke fra kommandoen, `ListingDetails` har typen, listen beder kun om `Offer`. De gamle tests opdateres med typen.
- **Manuelt mod den kørende app:** F1, F2 (med et forsøg på at sende `type`), F4, F5, F6, F7 og A1, A9, A11 for den nye
  side.
- Til sidst AI-sikkerhedsgennemgang (`opret-foresporgsel-sikkerhed.md`), afprøvet mod appen.

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation og beslutningerne.
2. Domain: `ListingType` og `Listing.Type`, med tests. (Færdig: 5 nye tests i `ListingTests`, 110 i alt)
3. Application: typen i handlerne og `ListingDetails`, med tests. (Færdig: 5 nye tests, 115 i alt.
   `ListActiveListingsQueryHandler` tager typen som argument, så "Søges" kan genbruge den)
4. Infrastructure: kolonne, migration og indeks. (Færdig: `Type` i `ListingConfiguration`, indekset udvidet til
   `(Type, Status, CreatedAtUtc)`, migration `AddListingType`. **EF foreslog `defaultValue: 0`**, som ville have gjort
   de eksisterende annoncer ugyldige og skjult dem fra "Gives væk". Rettet til 1 (`Offer`) i migrationen. Kørt mod den
   lokale database 2026-09-29: "Kop" og "Glas" fik type 1 (F4), og "No changes have been made to the model".
   Afprøvet med en midlertidig forespørgsel, som blev slettet bagefter: den kom ikke med i "Gives væk" (F6), men
   detaljerne viste type 2 (F5))
5. API: `POST /api/requests`. (Færdig: `CreateRequest` i `ListingsController`, som deler den private metode
   `CreateOfType` med `Create`. Afprøvet 2026-09-29 med en testbruger og et token signeret med nøglen fra user secrets,
   slettet bagefter: uden token 401 (A15). Med token 201, og selv med `"type":1`, `status` og `ownerId` i JSON blev
   opslaget gemt som type 2 og status Aktiv (F1, F2, A8). `POST /api/listings` med `"type":2` gav type 1 (F2).
   Ugyldige felter gav 400 med 3 fejl. Skiftevis oprettelse af annoncer og forespørgsler gav 429 efter 10 forsøg i
   alt, så kvoten er fælles (F7). Detaljerne viste type 2 (F5), og forespørgslen var ikke i "Gives væk" (F6). Første
   F6-tjek gav et falsk alarm, fordi testen selv havde oprettet annoncer med samme titel; tjekket blev gentaget på id)
6. Web: formular, bekræftelse, menulink og type på detaljesiden. (Færdig: `CreateListing.razor` har begge adresser
   og vælger typen og teksterne ud fra adressen, `ListingApiClient.CreateAsync` vælger endpoint ud fra typen,
   `ListingTypeText`, menulink og mærke på detaljesiden. Afprøvet 2026-09-29 med en testbruger, slettet bagefter:
   uden login 302 til login med `ReturnUrl` (A1), uden antiforgery 400 (A9), overskrift, knap, hjælpetekst og
   menulink på dansk (F8), "Din forespørgsel ... er oprettet" og "Se forespørgslen" til et opslag af type 2 (F1),
   `<script>` i titlen vist som tekst (A11), detaljesiden viste "Søges" og for en annonce "Gives væk" (F5), og kun
   annoncen kom med i "Gives væk" (F6). To testtjek fejlede først, fordi Blazor koder æ og ø i HTML og sætter en
   CSS-attribut på links. Tjekkene blev rettet, ikke appen)
7. Afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `opret-foresporgsel-sikkerhed.md`. Alaa har afprøvet siden)
8. Oversigt pr. fag. (Færdig, se `opret-foresporgsel-valgfag.md`)

## Beslutninger (Alaa, 2026-09-29)
1. **A:** samme `Listing` med en `ListingType`.
2. **Adresser:** `/foresporgsler/opret` og `POST /api/requests`. Detaljer på `/annoncer/{id}` for begge typer.
3. **Fælles grænse** på 10 opslag i timen for annoncer og forespørgsler tilsammen.
4. **Listen "Søges"** er næste feature.
