# Søges: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[soeges.md](soeges.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `ListingsController`, `ListingApiClient`,
`ListingListPage.razor` og rate limiting i `Program.cs` (Web), og ved at afprøve API og Web mod den kørende app
2026-09-29 uden login, med midlertidige forespørgsler, som blev slettet bagefter. Alaa har afprøvet siden i
browseren. Fund er markeret som **Bekræftet** eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| SL1 Alle kan se forespørgsler | OK: `/soeges` og `GET /api/requests` uden login |
| SL2 Kun forespørgsler | OK: kun type 2 på `/soeges`, kun type 1 på `/gives-vaek`, både i API og Web |
| SL3 Typen bestemmes af serveren | OK: `?type=1` til `/api/requests` gav stadig kun forespørgsler |
| SL4 Åbn detaljer | OK: kortet åbner detaljer med "Søges" (også afprøvet af Alaa) |
| SL5 Loft på API'et | I koden (`public-read` på `ListRequests`, samme politik som resten, som blev afprøvet i Gives væk, R1) |
| SL6 Rate limiting i Web | OK: skiftevis kald til begge lister gav 429 efter omkring 60 i alt |
| SL7 Tom liste | Ikke afprøvet (ville kræve at slette Alaas forespørgsel). Står i koden |
| SL8 Dansk side | OK: "Det andre søger", og "På vej" er væk |
| GV2, GV5, GV6, GV8, GV10 | OK: nyeste først, "Forrige" og "Næste" bliver på `/soeges`, `abc` giver side 1, kun 5 felter, tekst som tekst |
| `POST /api/requests` uden token | OK: stadig 401. Den åbne `GET` og den lukkede `POST` deler adresse uden at blande sig |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| T1 | Lav | **Ingen automatisk test af, at adressen vælger den rigtige type.** Hvis nogen byttede `Offer` og `Wanted` i `ListingsController` eller `ListingApiClient`, ville de 115 tests stadig være grønne. Kun den manuelle afprøvning fanger det. Det følger aftalen om kun at teste forretningslogik (ikke controllere og UI), men er et hul. | Bekræftet | Kendt, accepteret efter aftalen |
| T2 | Lav | Begge lister og detaljerne deler API'ets loft (`public-read`, 300/min pr. IP), og Web deler det også (R1). Med to lister er der nu flere sider, der trækker på samme kvote. | Bekræftet | Kendt fra R1. Løsning B (kun Web kan nå API'et) til drift |
| T3 | Info | **Godt:** Fælles kvote i Web for begge lister, så man ikke kan fordoble ved at skifte (beslutning 2). | Bekræftet | Ingen handling |
| T4 | Info | **Godt:** Ingen ændring i Domain, Application eller Infrastructure. Alle regler for listen (12 pr. side, kun aktive, kun 5 felter, sidetal) gælder derfor automatisk for "Søges". Der er ingen ny kode, hvor de kan glemmes. | Bekræftet | Ingen handling |
| T5 | Info | **Godt:** Den ubrugte `ComingSoon.razor` og dens CSS er fjernet, så der ikke ligger en død side med forældet tekst. | Bekræftet | Ingen handling |

**Ikke fundet:** XSS, lækage af beskrivelse eller ejer, typen fra klienten, omgåelse af Web's kvote ved at skifte liste.

## Vigtig lærdom (fag 1)
Denne feature er næsten kun genbrug, og det er i sig selv en sikkerhedsgevinst: Jo færre steder en regel står, jo
færre steder kan den glemmes (T4). Men genbrug flytter risikoen til det sted, der vælger mellem varianterne, her
adressen, der vælger typen. Det sted er ikke dækket af automatiske tests (T1), så det skal afprøves hver gang.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| T1 ingen test af typevalget | ... | ... |
| T2 fælles API-kvote | Til drift (R1, løsning B) | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
