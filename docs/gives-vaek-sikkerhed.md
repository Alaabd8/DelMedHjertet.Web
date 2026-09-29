# Gives væk: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[gives-vaek.md](gives-vaek.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `ListActiveListingsQueryHandler`, `ListingRepository`,
`ListingsController`, `ListingApiClient`, `GivesVaek.razor` og rate limiting i `Program.cs` (Web), og ved at afprøve
API og Web mod den kørende app 2026-09-29 uden login, med midlertidige testannoncer, som blev slettet bagefter.
Alaa har afprøvet siden i browseren. Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller
**Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| GV1 Offentlig liste | OK: `/gives-vaek` uden login |
| GV2 Nyeste først | OK |
| GV3 Åbn detaljer | OK: kortet linker til `/annoncer/{id}` (også afprøvet af Alaa) |
| GV4 Højst 12 | OK: `pageSize=10000` gav stadig 12 |
| GV5 Sidevisning | OK: 12 + "Næste" på side 1, 4 + "Forrige" på side 2 |
| GV6 Ugyldigt sidetal | OK: `abc`, 0 og -1 gav side 1. Side 99 og `int.MaxValue` gav en tom side uden fejl |
| GV7 Kun aktive | I koden (`Where(Status == Active)`), men kan ikke afprøves, før der findes flere statusser |
| GV8 Kun nødvendige data | OK: API-kortet har kun 5 felter, testen `SummaryContainsOnlyFiveFields` låser dem |
| GV9 Rate limiting | OK i Web: cirka 60 visninger i minuttet, derefter 429. Se dog R1 |
| GV10 Tekst som tekst | OK: `<script>` i titlen blev vist som tekst |
| GV11 Ingen interne fejl | OK: med API'et slukket kom en generel dansk besked |
| GV12 Tom liste | Ikke afprøvet (ville kræve at slette Alaas annoncer). Står i koden |
| GV13 Indeks | OK: `IX_Listings_Status_CreatedAtUtc` findes i databasen |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| R1 | **Middel** | **Rate limiting kan omgås ved at kalde API'et direkte.** Grænsen på 60 i minuttet ligger i Web. API'et (`https://localhost:7011/api/listings`) er selv åbent uden login og har ingen grænse. Afprøvet: 150 direkte kald i træk gav 150 × 200. Det samme gælder `GET /api/listings/{id}` (N2). En scraper vil kalde API'et, ikke siden (A04). | Bekræftet (afprøvet) | **Rettet (løsning A)**: politikken `public-read` i API'et giver højst 300 kald i minuttet pr. IP på både listen og detaljerne. Afprøvet: 320 direkte kald gav 300 × 200 og 20 × 429, og detaljerne gav derefter også 429. Opret (POST) har sin egen politik og gav stadig 401 uden token. Løsning B (kun Web kan nå API'et) står som krav til drift |
| R2 | Lav | Offset-sidevisning: en meget høj side (fx 8000 med 100.000 annoncer) får databasen til at springe mange rækker over via indekset. Med 60/min i Web er det uskadeligt, men sammen med R1 kan det gøres mange gange. | Sandsynligt | Følger R1 |
| R3 | Lav | 429-svaret fra Web er ren tekst og ikke en dansk side i appens design (samme som G7 ved login). | Bekræftet | Kendt, til produktion |
| R4 | Lav | Rate limiting pr. IP virker ikke korrekt bag en proxy, fordi alle så har proxyens IP (samme som G7). | Bekræftet, kendt | Til produktion |
| R5 | Info | **Godt:** Klienten kan kun vælge sidetal. Antal pr. side er en konstant på serveren, og et kæmpe sidetal giver en tom side uden databasekald og uden regnefejl (overflow). | Bekræftet | Ingen handling |
| R6 | Info | **Godt:** Listen og detaljesiden deler ingen data ud over det nødvendige: kortet har ikke engang beskrivelsen eller ejerens navn. | Bekræftet | Ingen handling |
| R7 | Info | **Godt:** Login og liste har hver sin kvote. Man kan ikke låse login for andre ved at kigge på listen. | Bekræftet | Ingen handling |

**Ikke fundet:** XSS (GV10 afprøvet), SQL injection (EF Core og `int`), lækage af ejer eller beskrivelse (GV8),
fejltekster i svar (GV11).

## Forslag til rettelse af R1 (kræver Alaas beslutning)

| Løsning | Hvad | Fordel | Ulempe |
|---|---|---|---|
| **A. Grænse i API'et pr. klient-IP** | En generøs grænse (fx 120/min) på de åbne GET-endpoints i API'et | Lukker omgåelsen, lille ændring | Når Web kalder, ser API'et Web-serverens IP, så alle besøgende deler API'ets grænse. Den skal derfor sættes højere end Web's |
| **B. API'et kun tilgængeligt for Web** | I drift eksponeres API'et ikke på internettet (kun internt netværk eller kræver en nøgle fra Web) | Den rigtige løsning i drift. Så findes der kun én indgang, og Web's grænse gælder | Handler om hosting og kan ikke vises lokalt |
| **C. Dokumentér som kendt begrænsning** | Ingen kodeændring | Ingen risiko for at ødelægge noget | Hullet findes stadig lokalt |

**Valgt af Alaa:** A. B skrives ind som krav til drift.

**Om værdien:** Forslaget sagde fx 120. Den blev 300, fordi alle Web's kald kommer fra Web-serverens IP og deler
API'ets kvote. Med 120 kunne to aktive besøgende (hver op til 60 i minuttet i Web) bruge hele API'ets kvote, så siden
fejlede for alle. **Ulempen er afprøvet:** Når kvoten er brugt op, viser Web "Annoncerne kunne ikke hentes lige nu"
for alle besøgende (lokalt deler Web og en direkte angriber samme IP). En angriber, der kalder API'et direkte fra samme
IP som Web, kan derfor stadig forstyrre siden. Derfor er B den rigtige løsning i drift.

## Vigtig lærdom (fag 1)
Specifikationen lagde bevidst grænsen i Web (beslutning 3), fordi API'et kun ser Web's IP. Det var rigtigt for sidens
kvote, men overså, at API'et selv er åbent. Fundet kom først frem, fordi gennemgangen afprøvede API'et direkte og
ikke kun siden. En beslutning i specifikationen kan altså være rigtig og stadig efterlade et hul ved siden af.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| R1 omgåelse via API | Rettet med A, B til drift | ... |
| R2 dybe sider | ... | ... |
| R3, R4 (kendte) | Til produktion | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
