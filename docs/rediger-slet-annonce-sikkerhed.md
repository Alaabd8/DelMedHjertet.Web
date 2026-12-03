# Redigér og slet egne opslag: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[rediger-slet-annonce.md](rediger-slet-annonce.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Listing.Edit`, `EditListingCommandHandler`,
`DeleteListingCommandHandler`, `OwnListing`, `ListingInputRules`, `ListingsController`, API'ets `Program.cs`,
`ListingApiClient`, `EditListing.razor`, `ListingDetailsPage.razor` og `ListingFormModel`, og ved at afprøve API'et
mod den kørende app 2026-11-29 på en testport med en midlertidig signeringsnøgle (ikke de rigtige user secrets) og to
testbrugere på `@admintest.local`, som blev slettet bagefter. Alaa afprøvede Web i browseren. Alaas egne data blev ikke
rørt. Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Kort fortalt (til eksamen)
Det vigtigste var at sikre, at **kun ejeren** kan rette og slette, også når nogen kalder API'et direkte. Det er
afprøvet: en anden bruger fik 404 og kunne ikke se, om opslaget fandtes. Afprøvningen fandt også en gammel fejl:
en for stor forespørgsel gav 500 i stedet for 413, også ved Opret. Den er rettet.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| RS1 Kun logget ind | OK: `PUT` og `DELETE` uden token gav 401. `/annoncer/1/rediger` uden login sendte videre til login |
| RS2 Kun ejeren | OK: en anden bruger fik 404 på `PUT` og `DELETE`, og opslaget var uændret. Samme svar som for et id, der ikke findes. I Web viste Alaas test ingen knapper for en anden bruger |
| RS3 Ejer og type kan ikke ændres | OK: `ownerId: 999`, `type: 2` og `status: 2` i JSON havde ingen virkning (typen var stadig 1) |
| RS4 Samme regler som Opret | OK: tom titel og for kort by gav 400 med begge danske beskeder. Valideringen ligger i `ListingInputRules`, som Opret også bruger |
| RS5 Kun ledigt opslag kan rettes | OK: efter en reservation gav `PUT` 409 med en dansk besked. I Web forsvinder Redigér, når opslaget er reserveret |
| RS6 Rettelsen gemmes | OK: detaljesiden viste de nye værdier. Oprettelsestidspunktet er uændret (test) |
| RS7 Slet fjerner opslaget | OK: `DELETE` gav 200, derefter gav `GET` 404 |
| RS8 Slet virker altid | OK: et reserveret opslag blev slettet, og reservationerne i databasen gik fra 1 til 0 (cascade) |
| RS9 Fjernet af admin er låst | OK: `PUT` og `DELETE` gav 404 på et opslag med status Fjernet |
| RS10 Bekræftelse | OK i Alaas browsertest: "Slet" viser først bekræftelsen, "Fortryd" beholder opslaget |
| RS11 Anti-CSRF | Ikke afprøvet separat. Formularerne har antiforgery-token (`EditForm` og `<AntiforgeryToken />`), samme mekanisme som er afprøvet i L8 og AR9 |
| RS12 Rate limiting | OK: kald nr. 31 fra samme bruger gav 429. En anden bruger havde sin egen kvote |
| RS13 Neutral logning | OK i koden: kun opslags-id og bruger-id |
| RS14 Ugyldigt id | OK: 0, -1 og 999999 gav 404 |
| RS15 Begrænset størrelse | OK efter rettelse (K1): over 32 KB gav 413 |
| RS16 Dansk og tydelig side | OK i Alaas browsertest |
| Beslutning 1 Forespørgsler | OK: en forespørgsel kunne rettes og slettes (API og browser) |

Automatiske tests: 33 nye (8 i Domain, 24 i Application, 1 i Infrastructure). I alt 282 bestået.

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| K1 | Lav | **For stor forespørgsel gav 500 i stedet for 413.** `[RequestSizeLimit]` afviste forespørgslen korrekt, men den fælles fejlhåndtering (`UseExceptionHandler`) lavede alle undtagelser om til 500. Fejlen fandtes også i Opret og registreringen, men var aldrig afprøvet (A04, A05) | Bekræftet (afprøvet) | **Rettet** på Alaas ønske: `StatusCodeSelector` bruger statuskoden fra `BadHttpRequestException`. Afprøvet: `PUT` og `POST /api/listings` over 32 KB og `POST /api/users` over 8 KB gav 413. Andre fejl giver stadig 500 uden detaljer |
| K2 | Lav | Reserverer nogen i præcis samme øjeblik, som ejeren sletter, afviser databasens fremmednøgle reservationen (SQL-fejl 547), eller de to låser hinanden (deadlock, SQL-fejl 1205). Begge endte som en generel fejl (500). Ingen data gik tabt | **Bekræftet (afprøvet 2026-12-03)**: 30 samtidige runder gav 500 i 28. API-loggen viste fremmednøglefejlen `FK_Reservations_Listings_ListingId` | **Rettet** på Alaas ønske: `ReservationRepository` oversætter fremmednøglefejlen til `ListingDeletedException`, og handleren svarer "Annoncen findes ikke" (404). Et deadlock (set i 1 runde efter første rettelse) prøves igen én gang. Afprøvet igen: 2 × 30 runder gav 0 × 500 (59 × 404 og 1 × 200, hvor reservationen nåede først og blev slettet med opslaget). 0 reservationer tilbage. 1 ny test. Selve genforsøget ved deadlock opstod ikke i de 60 runder og er derfor ikke set i aktion |
| K3 | Lav | Den, der har reserveret, får ingen besked, når ejeren sletter opslaget. Reservationen forsvinder bare | Bekræftet (koden) | Forslag: accepter. Samme som i dag, når en ejer sletter sin konto. Appen har ingen notifikationer |
| K4 | Lav | Et dobbeltklik på "Ja, slet" giver appens 404-side i stedet for en venlig besked, fordi opslaget allerede er væk, når andet klik når frem | Sandsynligt (koden) | Forslag: accepter. Sletningen er sket, og 404 er korrekt |
| K5 | Info | RS9 forhindrer ejeren i at slette et opslag, som admin har fjernet. Men sletter ejeren hele sin konto, slettes alle opslag, også de fjernede (cascade fra før). Retten til at blive glemt vejer her tungere end sporet af admins indgriben | Bekræftet (koden) | Forslag: accepter. Sporet ligger også i revisionsloggen (AD12) |
| K6 | Info | **Godt:** ejerskabstjekket står ét sted (`OwnListing`) og reglerne for felterne ét sted (`ListingInputRules` i Application og `ListingFormModel` i Web). Redigér og Slet kan ikke få forskellige regler, og Opret og Redigér validerer ens | Bekræftet (koden) | Ingen handling |
| K7 | Info | **Godt:** ejerskab tjekkes før validering. En fremmed får 404, også med ugyldige data, så fejlbeskederne kan ikke bruges til at finde ud af, om et opslag findes | Bekræftet (test) | Ingen handling |

**Ikke fundet:** rettelse eller sletning af andres opslag, ændring af ejer eller type, XSS (Razor viser tekst som
tekst), ændring af tilstand med GET (Slet kræver to POST-trin), titel eller beskrivelse i loggen.

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| K1 | ~~Ret~~ Rettet og afprøvet på Alaas ønske | Gjort |
| K2 | ~~Accepter~~ Rettet og afprøvet på Alaas ønske | Gjort |
| K3, K4, K5 | Accepter som kendte begrænsninger | Ingen |

## Vigtig lærdom (fag 1)
- **Afprøv mod den kørende app (igen):** `[RequestSizeLimit]` stod på Opret, så koden så rigtig ud. Først en rigtig
  for stor forespørgsel viste, at svaret var 500 og ikke 413. Fejlen var gammel og fandtes tre steder.
- **Tidligere valg betalte sig:** `ListingRepository.DeleteAsync` fandtes allerede, fordi Alaa ville have ens
  repositories, og databasen havde allerede cascade fra opslag til reservationer. Sletningen krævede ingen ny kode i
  Infrastructure og ingen migration.
- **Samme regel, ét sted:** den gentagne lærdom "samme regel, to indgange" (P1, Q3, R1) blev brugt fra starten. Derfor
  blev ejerskabstjekket og valideringen lagt i fælles klasser i stedet for at blive kopieret.
- **Testværktøjet kan narre (igen):** den første oprydning af testdata fejlede på grund af `QUOTED_IDENTIFIER` i
  sqlcmd (samme fejl som under Admin). Den blev opdaget, fordi scriptet talte testbrugerne bagefter, og ryddet op i
  hånden. Scriptet er rettet.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.** Alaa valgte selv at bygge featuren (mulighed C), godkendte de fem
beslutninger og afprøvede Web i browseren.

| Fund | Beslutning | Begrundelse |
|---|---|---|
| K1 500 i stedet for 413 | Rettet | ... |
| K2 reservation og sletning samtidig | Rettet | ... |
| K3 ingen besked til den, der reserverede | ... | ... |
| K4 dobbeltklik på "Ja, slet" | ... | ... |
| K5 kontosletning sletter fjernede opslag | ... | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
