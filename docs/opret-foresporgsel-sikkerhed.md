# Opret forespørgsel: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[opret-foresporgsel.md](opret-foresporgsel.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Listing`, `ListingType`, `CreateListingCommandHandler`,
`ListActiveListingsQueryHandler`, `ListingRepository`, `ListingConfiguration`, migrationen `AddListingType`,
`ListingsController`, `ListingApiClient`, `CreateListing.razor` og `ListingDetailsPage.razor`, og ved at afprøve API
og Web mod den kørende app 2026-09-29 med testbrugere, som blev slettet bagefter. Alaa har afprøvet siden i
browseren. Fund er markeret som **Bekræftet** eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| F1 Opret forespørgsel | OK: gennem både API og Web, gemt som type 2 |
| F2 Typen bestemmes af serveren | OK: `"type":1` til `/api/requests` gav type 2, `"type":2` til `/api/listings` gav type 1. Testen `CommandHasNoTypeField` låser kommandoens felter |
| F3 Typen kan ikke ændres | OK: ingen offentlig setter (test), og ukendt type (0, 99) afvises i Domain (tests) |
| F4 Eksisterende annoncer bevares | OK: "Kop" og "Glas" fik type 1 og står stadig under "Gives væk" |
| F5 Detaljesiden viser typen | OK: "Søges" og "Gives væk" |
| F6 "Gives væk" viser kun annoncer | OK: afprøvet både i API og Web |
| F7 Fælles kvote | OK: skiftevis annoncer og forespørgsler gav 429 efter 10 forsøg i alt |
| F8 Dansk side | OK |
| A1, A8, A9, A11, A15 for den nye side | OK: login-krav, ingen mass assignment (`status` og `ownerId` i JSON ignoreret), antiforgery, tekst som tekst og token-krav |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| Q1 | **Middel (fanget før skade)** | **Migrationen ville have ødelagt eksisterende data.** EF genererede `defaultValue: 0` for den nye kolonne `Type`. 0 er ikke en gyldig `ListingType`, så "Kop" og "Glas" ville have fået en ugyldig type og være forsvundet fra "Gives væk" (A08 Software and Data Integrity). | Bekræftet (set i den genererede migration) | **Rettet før kørsel**: `defaultValue: 1` med en kommentar i migrationen |
| Q2 | Lav | Kolonnen `Type` har nu en databasestandard på 1 (`DF__Listings__Type__...`). Appen sætter altid typen selv, men en række indsat direkte med SQL uden `Type` bliver stille til en annonce. | Bekræftet (set i databasen) | Accepteret. Kun relevant ved manuel SQL |
| Q3 | Lav | Forespørgsler kan i dag kun findes via linket "Se forespørgslen" efter oprettelse. Listen "Søges" mangler (bevidst, beslutning 4). | Bekræftet | Næste feature |
| Q4 | Info | Detaljeadressen er `/annoncer/{id}` for begge typer, og id'erne deles. Kendt kompromis i specifikationen. | Bekræftet | Accepteret |
| Q5 | Info | **Godt:** Typen kan ikke komme fra klienten nogen steder: ikke i kommandoen (test), ikke i Web's kald (adressen vælger), og API'et sætter den ud fra adressen. Tre lag, samme regel. | Bekræftet | Ingen handling |
| Q6 | Info | **Godt:** Fælles kvote betyder, at man ikke kan fordoble spam ved at skifte type (F7). | Bekræftet | Ingen handling |
| Q7 | Info | **Godt:** Én formular, én handler og én detaljeside for begge typer. Alle sikkerhedsregler fra Opret annonce (A1-A17) gælder derfor automatisk for forespørgsler, uden at kunne glemmes ét sted. | Bekræftet | Ingen handling |

**Ikke fundet:** mass assignment af type, status eller ejer, XSS, manglende login eller token, omgåelse af kvoten.

## Vigtig lærdom (fag 1)
- **Genereret kode skal læses.** EF's migration så rigtig ud og ville have kørt uden fejl, men den ville have givet
  eksisterende data en ugyldig værdi. Det blev fanget, fordi specifikationen havde kravet F4 ("eksisterende annoncer
  bevares"), og fordi migrationen blev læst, før den blev kørt.
- **Test kan tage fejl.** Tre af AI'ens egne testtjek slog forkert ud: én gang fordi testen selv havde oprettet
  annoncer med samme titel, og to gange fordi Blazor koder æ og ø og sætter en CSS-attribut på links. Hver gang blev
  tjekket undersøgt, før koden blev ændret. Ingen af dem var fejl i appen.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| Q1 migration | Rettet før kørsel | ... |
| Q2 databasestandard | ... | ... |
| Q3 "Søges"-liste | Næste feature | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
