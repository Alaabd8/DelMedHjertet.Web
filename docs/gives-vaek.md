# Gives væk: specifikation

**Status:** GODKENDT af Alaa (2026-09-29), inklusive de fire beslutninger nederst. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `gives-vaek-valgfag.md`.

## Formål (brugerhistorie)
Som besøgende vil jeg **se en liste over annoncer og åbne en annonces detaljer**, så jeg kan finde ting, der gives
væk.

## Afgrænsning
**Med:** siden `/gives-vaek` med de aktive annoncer, nyeste først, 12 pr. side, med "Forrige" og "Næste". Hvert kort
viser titel, kategori, by og dato og linker til detaljesiden `/annoncer/{id}`, som allerede findes (Vis annonce).

**Ikke med (bevidst):** filtrering på by og kategori (forsidens "Vælg en by" og kategori-knapper), søgning, "Mine
annoncer" på Min side, billeder og "Søges". De kommer som egne features bagefter.

## Løsning i lagene
Flow: Blazor-side → `ListingApiClient.GetPageAsync` (Web) → `GET /api/listings?page=2` (API) →
`ListActiveListingsQueryHandler` (Application) → `IListingRepository.GetActivePageAsync` (Infrastructure) → database.

| Lag | Ansvar |
|---|---|
| Domain | Ingen ændringer. |
| Application | `ListingSummary` (kun det, et kort viser), `ListingPage` (annoncerne, sidetal og om der er flere sider), og `ListActiveListingsQueryHandler`, der retter et ugyldigt sidetal og fastlægger sidestørrelsen. Kontrakten `IListingRepository` får én ny metode. |
| Infrastructure | `ListingRepository.GetActivePageAsync`: kun aktive, nyeste først, `Skip`/`Take`. Ny migration med et indeks på `(Status, CreatedAtUtc)`, så listen er hurtig med mange annoncer. |
| API | `GET /api/listings?page={n}` med `[AllowAnonymous]` og rate limiting pr. IP-adresse. |
| Web | Siden `/gives-vaek` erstatter "På vej" (`ComingSoon.razor` beholder kun `/soeges`). |

**Et bevidst brud på et mønster:** `IListingRepository` og `IUserRepository` har i dag de samme fire metoder. Listen
kræver en femte metode, som kun annoncer har brug for. Mønsteret er "de samme grundmetoder", og en liste er et behov,
der kun gælder annoncer (ISP: `IUserRepository` skal ikke have en metode, den ikke bruger).

**Hvorfor sidestørrelsen ligger på serveren:** Klienten sender kun sidetallet. Hvis klienten også kunne vælge antal,
kunne man bede om 100.000 annoncer i ét kald.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| GV1 | Alle kan se listen | `/gives-vaek` virker uden login og viser aktive annoncer | Funktion |
| GV2 | Nyeste først | Annoncerne står efter oprettelsestid, nyeste øverst | Funktion |
| GV3 | Åbn detaljer | Et klik på et kort åbner `/annoncer/{id}` | Funktion |
| GV4 | Højst 12 pr. side, fastsat af serveren | Der findes ingen parameter for antal. Selv med `?pageSize=10000` kommer der højst 12 | A04 |
| GV5 | Sidevisning | "Næste" vises kun, når der er flere annoncer. "Forrige" vises kun efter side 1 | Brugbarhed |
| GV6 | Ugyldigt sidetal giver side 1 | `page=0`, `page=-1` og `page=abc` giver side 1 uden fejl. Et sidetal efter sidste side giver en tom side med en besked | A03 / A05 |
| GV7 | Kun aktive annoncer | Annoncer med en anden status end "Aktiv" kommer aldrig med | A01 |
| GV8 | Kun nødvendige data | Hvert kort i API-svaret har kun id, titel, kategori, by og dato. Ingen ejer-id, e-mail, navn eller beskrivelse | A01 / A02 |
| GV9 | Rate limiting pr. IP | Mere end 60 kald i minuttet fra samme IP til listen giver 429 og en dansk besked i Web | A04 |
| GV10 | Tekst vises som tekst | En titel som `<script>alert(1)</script>` vises som tekst i listen (samme som S6) | A03 |
| GV11 | Ingen interne fejl vises | Med API'et slukket viser siden en generel dansk besked uden teknisk tekst | A05 / A09 |
| GV12 | Tom liste | Uden annoncer står der "Der er ingen annoncer endnu" og et link til "Opret annonce" | Brugbarhed |
| GV13 | Hurtig med mange annoncer | Databasen har et indeks på `(Status, CreatedAtUtc)`, så den ikke skal læse hele tabellen | A04 |

**Værdier til godkendelse:** 12 pr. side og 60 kald i minuttet pr. IP er mine forslag.

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar (krav) |
|---|---|---|
| **S**poofing | Ikke relevant: listen er offentlig og ændrer intet | - |
| **T**ampering | Ikke relevant: kun læsning. Manipuleret `page` håndteres af GV6 | GV6 |
| **R**epudiation | Ikke relevant: ingen handling | - |
| **I**nformation disclosure | Listen afslører skjulte annoncer eller ejernes data | GV7, GV8 |
| **D**enial of service | Bede om enorme sider, eller kalde listen tusindvis af gange (scraping) | GV4, GV9, GV13 |
| **E**levation of privilege | Script i en titel kører i andres browser (stored XSS) | GV10 |

**Kendte begrænsninger (forslag):**
- Rate limiting pr. IP virker ikke korrekt bag en proxy (samme som G7 i Login), og grænsen er pr. API-proces.
- Web kalder API'et fra serveren, så API'et ser Web-serverens IP og ikke brugerens. Grænsen skal derfor ligge i
  **Web** (brugerens IP), ellers deler alle besøgende samme kvote. Se beslutning 3.
- Offset-sidevisning (`Skip`/`Take`) kan vise en annonce to gange, hvis der oprettes nye, mens man bladrer. Det er
  acceptabelt for en MVP.

## Test og kontrol
- **Automatisk (forretningslogik, med fakes):** handleren retter sidetal ≤ 0 til 1, beder altid om 12, beregner "flere
  sider", og `ListingSummary` har præcis de 5 tilladte felter (GV4, GV6, GV8).
- **Manuelt mod den kørende app:** GV1-GV3, GV5-GV7, GV9-GV12. GV13 kontrolleres i migrationen.
- Til sidst AI-sikkerhedsgennemgang (`gives-vaek-sikkerhed.md`), afprøvet mod appen.

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation.
2. Application: `ListingSummary`, `ListingPage`, handler og den nye metode i `IListingRepository`, med tests.
   (Færdig, se `ListActiveListingsTests`, 10 tests)
3. Infrastructure: `GetActivePageAsync` og migration med indekset. (Færdig: `ListingRepository.GetActivePageAsync`,
   indeks i `ListingConfiguration`, migration `AddListingListIndex`. Kørt mod den lokale database 2026-09-29:
   indekset `IX_Listings_Status_CreatedAtUtc` findes, og "No changes have been made to the model" (GV13))
4. API: `GET /api/listings?page=`. (Færdig. Afprøvet mod det kørende API 2026-09-29 uden token og med 14
   midlertidige testannoncer, som blev slettet bagefter: side 1 gav 12 annoncer, nyeste først, med `hasNext`; side 2
   gav de sidste 4 med `hasPrevious` (GV2, GV5). Hvert kort havde kun id, titel, kategori, by og dato, og hverken
   beskrivelse eller ejer (GV8). `page=0`, `-1` og `abc` gav side 1, `pageSize=10000` gav stadig 12, og
   `page=2147483647` og `page=99` gav en tom side uden fejl (GV4, GV6))
5. Web: siden `/gives-vaek`, kort, sidevisning og rate limiting. (Færdig: `GivesVaek.razor`,
   `ListingApiClient.GetPageAsync`, `ListingDateText` (fælles dato for listen og detaljesiden), CSS, rate limiting i
   `Program.cs`, og `/gives-vaek` fjernet fra `ComingSoon.razor`. Afprøvet 2026-09-29 uden login med 14 midlertidige
   testannoncer, som blev slettet bagefter: 12 kort på side 1 med "Næste", 4 på side 2 med "Forrige" (GV1, GV5). Nyeste
   først, og kortet linker til `/annoncer/{id}` (GV2, GV3). En titel med `<script>` blev vist som tekst (GV10).
   Hverken beskrivelse eller ejer på siden (GV8). `abc`, 0 og -1 gav side 1, side 99 gav beskeden om ingen annoncer
   (GV6). Omkring 60 kald gav 429 med dansk besked, mens `/annoncer/1` stadig virkede (GV9). Et fast minutvindue kan
   nulstilles midt i en test, så det præcise antal varierer lidt. Med API'et slukket kom den generelle danske besked
   (GV11). GV12 (tom liste) er ikke afprøvet, fordi det ville kræve at slette Alaas egne annoncer)
6. Manuel afprøvning og AI-sikkerhedsgennemgang. (Færdig, se `gives-vaek-sikkerhed.md`. Alaa har afprøvet siden)
7. Oversigt pr. fag i `gives-vaek-valgfag.md`. (Færdig)

## Beslutninger (Alaa, 2026-09-29)
1. 12 annoncer pr. side.
2. Kortene viser ikke ejerens navn. Kun detaljesiden gør.
3. Rate limiting i Web på brugerens IP, 60 kald i minuttet.
4. Filtrering på by og kategori venter til næste feature.
