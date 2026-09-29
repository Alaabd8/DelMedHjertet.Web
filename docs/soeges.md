# Søges: specifikation

**Status:** GODKENDT af Alaa (2026-09-29), inklusive de tre beslutninger nederst (alle som anbefalet). Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `soeges-valgfag.md`.

## Formål (brugerhistorie)
Som besøgende vil jeg **se en liste over forespørgsler og åbne en forespørgsels detaljer**, så jeg kan se, hvad andre
mangler, og måske give dem det.

Det er spejlbilledet af "Gives væk": samme liste, men med forespørgsler (`ListingType.Wanted`) i stedet for annoncer.

## Afgrænsning
**Med:** siden `/soeges` med aktive forespørgsler, nyeste først, 12 pr. side, "Forrige" og "Næste", og kort, der
linker til detaljesiden `/annoncer/{id}` (som allerede viser mærket "Søges"). "På vej"-siden forsvinder.

**Ikke med (bevidst):** filtrering på by og kategori, kontakt mellem brugere, "Mine opslag" og billeder.

## Genbrug (det meste findes allerede)

| Lag | Findes | Nyt i denne feature |
|---|---|---|
| Domain | `Listing`, `ListingType.Wanted` | Intet |
| Application | `ListActiveListingsQueryHandler(type, page)`, `ListingPage`, `ListingSummary` | Intet. Handleren tager allerede typen (det var bevidst i Opret forespørgsel) |
| Infrastructure | `GetActivePageAsync(type, ...)` og indekset `(Type, Status, CreatedAtUtc)` | Intet |
| API | `GET /api/listings?page=` (kun `Offer`) og politikken `public-read` | `GET /api/requests?page=` (kun `Wanted`), samme regler og samme loft |
| Web | `GivesVaek.razor`, `GetPageAsync`, rate limiting for `/gives-vaek` | Samme side også for `/soeges`, klienten vælger endpoint ud fra typen, rate limiting også for `/soeges`, og `ComingSoon.razor` slettes |

**Én side til begge lister:** Ligesom formularen i Opret forespørgsel bruges den samme side til begge lister, og
adressen bestemmer typen. Siden omdøbes fra `GivesVaek.razor` til `ListingListPage.razor`, fordi den ikke længere kun
viser "Gives væk".

## Krav og acceptkriterier

Reglerne fra Gives væk gælder uændret for listen: **GV2** (nyeste først), **GV4** (højst 12, fastsat af serveren),
**GV5** (sidevisning), **GV6** (ugyldigt sidetal giver side 1), **GV7** (kun aktive), **GV8** (kun 5 felter),
**GV10** (tekst som tekst), **GV11** (ingen interne fejl) og **GV13** (indeks). De nye krav er:

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| SL1 | Alle kan se forespørgsler | `/soeges` virker uden login og viser aktive forespørgsler | Funktion |
| SL2 | Kun forespørgsler | En annonce vises aldrig under `/soeges`, og en forespørgsel aldrig under `/gives-vaek` | A01 |
| SL3 | Typen bestemmes af serveren | `GET /api/requests` giver altid `Wanted`. En parameter som `?type=1` ignoreres | A01 / A04 |
| SL4 | Åbn detaljer | Et klik på et kort åbner `/annoncer/{id}`, som viser mærket "Søges" | Funktion |
| SL5 | Samme loft på API'et | `GET /api/requests` bruger `public-read` (300/min pr. IP), så API'et ikke kan hentes uden grænse (R1) | A04 |
| SL6 | Rate limiting i Web | `/soeges` er begrænset pr. IP ligesom `/gives-vaek` | A04 |
| SL7 | Tom liste | Uden forespørgsler står der "Der er ingen forespørgsler endnu" og et link til "Opret forespørgsel" | Brugbarhed |
| SL8 | Dansk side | Overskriften "Det andre søger" (samme som menuen og forsiden bruger) | Brugbarhed |

## Trusselsmodel (STRIDE)
Truslerne fra Gives væk gælder også her (se `gives-vaek.md` og `gives-vaek-sikkerhed.md`). Det nye:

| Trussel | Eksempel | Forsvar |
|---|---|---|
| **T**ampering | Sende `?type=1` til `/api/requests` for at få annoncer, eller omvendt | SL3 |
| **I**nformation disclosure | Den forkerte type vises på listen og vildleder | SL2 |
| **D**enial of service | Skifte mellem de to lister for at få dobbelt kvote | SL5, SL6 (se beslutning 2) |

## Test og kontrol
- **Automatisk:** Ingen ny forretningslogik, så ingen nye tests. `AsksTheRepositoryForTheChosenTypeOnly` dækker
  allerede, at handleren beder om den type, den får. Det er et bevidst valg, ikke en glemt test.
- **Manuelt mod den kørende app:** SL1-SL8 og GV2, GV5, GV6, GV10 for `/soeges`.
- Til sidst AI-sikkerhedsgennemgang (`soeges-sikkerhed.md`).

## Rækkefølge (ét lag ad gangen)
Domain, Application og Infrastructure ændres ikke, så de springes over.
1. Godkend denne specifikation.
2. API: `GET /api/requests?page=`. (Færdig: `ListRequests` i `ListingsController`, som deler den private metode
   `ListOfType` med `List`. Afprøvet 2026-09-29 uden token med 13 midlertidige forespørgsler, slettet bagefter: 12 på
   side 1 med `hasNext`, resten på side 2, nyeste først, kun 5 felter (SL1, GV2, GV5, GV8). Kun forespørgsler, også med
   `?type=1` (SL2, SL3), og `/api/listings` viste stadig kun Glas og Kop. `page=abc` gav side 1 (GV6).
   `POST /api/requests` uden token gav stadig 401)
3. Web: fælles listeside, klient, rate limiting, og `ComingSoon.razor` slettes. (Færdig: `GivesVaek.razor` omdøbt til
   `ListingListPage.razor` med begge adresser og tekster efter typen, `GetPageAsync(type, page)`, `/soeges` i Web's
   rate limiting med fælles kvote, `ComingSoon.razor` og dens CSS slettet. Afprøvet 2026-09-29 uden login med 13
   midlertidige forespørgsler, slettet bagefter: overskriften "Det andre søger", 12 kort og "Næste", ingen "På vej"
   (SL1, SL8). Kun type 2 på `/soeges` og kun type 1 på `/gives-vaek` (SL2). "Forrige" peger på `/soeges` (GV5). Kortet
   åbner detaljer med "Søges" (SL4). `<script>` vist som tekst og ingen beskrivelse (GV8, GV10). `page=abc` gav side 1
   (GV6). Skiftevis kald til de to lister gav 429 efter omkring 60 i alt, så kvoten er fælles (SL6). SL7 (tom liste)
   er ikke afprøvet, fordi det ville kræve at slette Alaas egen forespørgsel)
4. Afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `soeges-sikkerhed.md`. Alaa har afprøvet siden)
5. Oversigt pr. fag. (Færdig, se `soeges-valgfag.md`)

## Beslutninger (Alaa, 2026-09-29)
1. Én fælles listeside, `ListingListPage.razor`, til både "Gives væk" og "Søges".
2. Fælles kvote i Web: 60 visninger i minuttet pr. IP for de to lister tilsammen.
3. Adressen er `GET /api/requests?page=`.
