# Markér som afhentet: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[marker-som-afhentet.md](marker-som-afhentet.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Reservation.MarkPickedUp`, `MarkPickedUpCommandHandler`,
`ReserveListingCommandHandler`, `ReservationConfiguration`, migrationen `AddReservationPickUp`,
`ReservationsController`, `ReservationApiClient` og `ListingDetailsPage.razor`, og ved at afprøve database, API og Web
mod den kørende app 2026-09-30 med testbrugere, som blev slettet bagefter. Alaas egne data blev ikke rørt. Fund er
markeret som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| MA1 Kun indloggede | OK: 401 uden token, ingen knap uden login |
| MA2 Kun ejeren | OK: den, der reserverede, og en fremmed fik samme 404 i API'et. I Web fik den, der reserverede, den venlige besked, og intet blev ændret |
| MA3 Kun aktiv reservation | OK: "ingen reservation" gav præcis samme svar som MA2 |
| MA4 Gemmes | OK: status 3 og tidspunkt, rækken bevaret |
| MA5 Givet væk | OK: væk fra "Gives væk", "Givet væk" på detaljesiden for alle, ingen knapper |
| MA6 Kan ikke reserveres igen | OK: 409 "Annoncen er givet væk." i API og Web, og databasens indeks afviste en direkte indsættelse |
| MA7 Kan ikke annulleres | OK: 404 for både den, der reserverede, og ejeren |
| MA8 Samtidighed | OK: "afhentet" mod "annullér" på samme tid, 5 af 5 gyldige runder med præcis én vinder og passende status |
| MA9 Frigiver kvoten | OK: den, der fik tingen, kunne reservere 3 nye |
| MA10 Anti-CSRF | OK: 400 uden token, intet ændret |
| MA11 Rate limiting | I koden: politikken `reserve`, samme som reservér og annullér (afprøvet i de features) |
| MA12 Dobbeltklik | OK: 404 i API'et og den venlige besked i Web, ingen rå fejlside |
| MA13 Neutral logning | OK i koden: kun annonce-id og bruger-id |
| MA14 Dansk side | OK |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| Y1 | Middel | **Slettefristen på 6 måneder er ikke bygget** (beslutning 6). Indtil den automatiske oprydning findes, gemmes annoncer, der er givet væk, med ejerens navn og by, og reservationen med modtagerens id, på ubestemt tid. Det er en afvigelse fra GDPR's opbevaringsbegrænsning (art. 5, stk. 1, litra e), så længe den ikke er bygget. | Bekræftet, kendt | Senere feature (beslutning 6) |
| Y2 | Lav | **Efter afhentning kan ingen se, hvem der fik tingen.** `GetReservationQueryHandler` viser kun den aktive reservation, så ejeren mister "Reserveret af …", når tingen er markeret som hentet. Oplysningen findes i databasen, men ikke i appen. | Bekræftet (koden) | Åben, fx i "Mine opslag" |
| Y3 | Lav | "Afhentet" kan ikke fortrydes (beslutning 3). Trykker ejeren ved en fejl, skal annoncen oprettes igen. Knappen står lige ved siden af "Frigiv annoncen". | Bekræftet, bevidst | Accepteret (beslutning 3) |
| Y4 | Lav | Ejeren kan markere som afhentet, selvom tingen aldrig blev hentet, og den, der reserverede, kan ikke gøre indsigelse. Det skader ikke andre brugere, men historikken afhænger af ejerens ærlighed. | Bekræftet, kendt | Accepteret (MVP) |
| Y5 | Info | Migrationen fjerner det gamle indeks, før det nye laves. I det korte øjeblik under en udrulning findes der ingen unik beskyttelse, og det nye indeks kan ikke laves, hvis der i mellemtiden er opstået dubletter. Lokalt uden brugere er det uden betydning. | Bekræftet (migrationen) | Note til drift |
| Y6 | Info | **Godt:** Det samme filtrerede indeks beskytter nu både "én aktiv reservation" og "aldrig igen efter afhentning". Én ændring i ét filter, afprøvet direkte mod databasen. | Bekræftet | Ingen handling |
| Y7 | Info | **Godt:** Samtidighedstokenet fra X1 beskyttede også denne feature (MA8) uden ny kode. | Bekræftet (afprøvet) | Ingen handling |
| Y8 | Info | **Godt:** Den, der reserverede, kan ikke selv markere som hentet og dermed låse annoncen for andre (MA2). | Bekræftet (afprøvet) | Ingen handling |

**Ikke fundet:** markering af andres annoncer (IDOR), markering uden login, CSRF, ny reservation efter afhentning,
annullering efter afhentning, rå fejlsider ved dobbeltklik, lækage af om en reservation findes.

## Forslag (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| Y1 | Byg den automatiske oprydning efter 6 måneder som en egen feature | Egen feature |
| Y2 | Vis "Givet til {navn} den {dato}" for ejeren og "Du fik denne ting" for modtageren | Lille |
| Y3 | En bekræftelse ("Er du sikker?") før "Markér som afhentet" | Lille |

## Vigtig lærdom (fag 1)
- **Gode beslutninger tidligere gjorde denne feature lille og sikker:** Én kilde til sandheden (reservationen), et
  filtreret indeks og et samtidighedstoken fra de to forrige features kunne genbruges direkte. Samtidighed (MA8) krævede
  ingen ny kode.
- **Migrationen blev læst for risici, før den blev kørt:** Ikke kun standardværdier, men også om det nye unikke indeks
  kunne laves med de data, der fandtes.
- **En GDPR-beslutning gav et åbent fund:** Alaas beslutning om 6 måneders opbevaring er rigtig, men så længe
  oprydningen ikke er bygget, er det et fund (Y1). Det er skrevet ærligt ned i stedet for at lade som om, det er løst.
- **Testuheld, ikke appfejl:** en runde i samtidighedstesten ramte grænsen på 10 nye annoncer i timen. Den blev ikke
  talt med.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| Y1 slettefrist | Senere feature | ... |
| Y2 hvem fik tingen | ... | ... |
| Y3 kan ikke fortrydes | ... | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
