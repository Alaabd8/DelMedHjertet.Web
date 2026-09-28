# Vis annonce: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[vis-annonce.md](vis-annonce.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `GetListingQueryHandler`, `ListingDetails`, `ListingsController`,
`ListingApiClient`, `ListingLookup` og `ListingDetailsPage.razor`, og ved at afprøve API og Web mod den kørende app
2026-09-28 uden login. Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| S1 Offentlig visning | OK: `/annoncer/1` og `GET /api/listings/1` virker uden login |
| S2 Dataminimering | OK: API-svaret har kun `id`, `title`, `description`, `category`, `city`, `createdAtUtc`, `ownerName`. Testen `DetailsContainNoOwnerIdOrEmail` låser feltlisten |
| S3 Ukendt id | OK: API 404. Web viser efter rettelsen af N1 den danske 404-side "Siden findes ikke" med status 404 |
| S4 Kun aktive | I koden, men kan ikke afprøves, før der findes flere statusser (reservation) |
| S5 Ugyldigt id | OK: 0 og -1 giver "findes ikke". `abc` passer ikke til ruten og giver 404-siden |
| S6 Tekst som tekst | OK: titel `<script>alert(1)</script>` og `<b>fed</b>` i beskrivelsen blev vist som tekst (HTML-kodet) |
| S7 Ingen interne fejl | OK: med API'et slukket viste Web "Annoncen kunne ikke hentes lige nu" uden teknisk tekst |
| S8 Dansk side | OK: dansk kategori og dato, "Oprettet af" |
| S9 Link efter oprettelse | OK (Alaa, i browseren) |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| N1 | Lav | Siden "Annoncen findes ikke" svarer med HTTP-status **200** i stedet for 404. Brugeren ser den rigtige besked, men søgemaskiner og værktøjer tror, siden findes (A05, forkert konfiguration). | Bekræftet (afprøvet) | **Rettet**: siden kalder `NavigationManager.NotFound()`, så appens 404-side vises med status 404. Første forsøg (sætte statuskoden selv) gav en tom side, fordi Blazor så forventer, at 404-siden overtager. 404-siden er oversat til dansk. Afprøvet: 999999, 0 og `abc` giver 404 og "Siden findes ikke", annonce 1 giver stadig 200 |
| N2 | Lav-middel | Der er ingen rate limiting på visning, og id'erne er fortløbende. Man kan hente alle aktive annoncer ved at tælle op, og hvert kald koster to databaseopslag (A04). Kendt begrænsning i specifikationen. | Bekræftet | Tages med i "Gives væk" |
| N3 | Lav | Ejerens fulde navn (som skrevet ved oprettelse) er offentligt for alle, også uden login. Det er Alaas beslutning, men brugeren får ikke at vide det, når kontoen oprettes (GDPR, gennemsigtighed). | Bekræftet | **Rettet**: registreringssiden viser "Dit navn vises på de annoncer, du opretter." under feltet Navn. Afprøvet |
| N4 | Info | **Godt:** `[Authorize]` står på hele controlleren, og kun `Get` er åbnet med `[AllowAnonymous]`. En ny metode er derfor lukket som standard. `Create` kræver stadig token. | Bekræftet | Ingen handling |
| N5 | Info | **Godt:** Skjult, ukendt og ugyldigt id giver præcis samme svar, så man ikke kan se forskel på "findes ikke" og "skjult" (S3-S5). | Bekræftet | Ingen handling |
| N6 | Info | **Godt:** Web sender intet token ved visning. Visning og oprettelse er adskilt, så en fejl i visningen ikke kan bruges til at oprette i en andens navn. | Bekræftet | Ingen handling |

**Ikke fundet:** XSS (S6 afprøvet), lækage af ejer-id eller e-mail (S2 afprøvet og testet), SQL injection (EF Core og
`int`-rute), fejltekster i svaret (S7 afprøvet).

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| N1 | Sæt `HttpContext.Response.StatusCode = 404`, når annoncen ikke findes | Lille |
| N3 | Skriv på registreringssiden, at navnet vises på dine annoncer | Lille |
| N2 | Rate limiting og sidevisning bygges ind i "Gives væk" | Næste feature |

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| N1 | Rettet | ... |
| N2 | Senere (Gives væk) | ... |
| N3 | Rettet | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
