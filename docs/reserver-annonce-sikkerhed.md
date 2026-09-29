# Reservér annonce: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[reserver-annonce.md](reserver-annonce.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Reservation`, `ReserveListingCommandHandler`,
`ReservationConfiguration`, `ReservationRepository`, `UserRepository.DeleteAsync`, `ReservationsController`,
`ReservationApiClient`, `ListingDetailsPage.razor` og `DeletePersonalData.razor`, og ved at afprøve database, API og
Web mod den kørende app 2026-09-29 og 2026-09-30 med testbrugere, som blev slettet bagefter. Alaa har afprøvet siden
i browseren. Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| RV1 Kun indloggede | OK: 401 uden token. Web viser kun "Log ind for at reservere", som sender tilbage efter login |
| RV2 Bruger fra tokenet | OK: et falsk `reservedById` i JSON blev ignoreret |
| RV3 Kun annoncer | OK: 400 i API'et, ingen knap i Web |
| RV4 Ikke egen annonce | OK: 400 og dansk besked, både i API og Web |
| RV5 Én aktiv pr. annonce | OK: 409 |
| RV6 Samtidighed | OK: 10 brugere på samme tid, to runder: 1 × 200 og 9 × 409, og 1 aktiv reservation. Loggen viste, at det unikke indeks stoppede de fleste |
| RV7 Reserverede annoncer | OK: væk fra "Gives væk", "Reserveret" på detaljesiden, og ikke hvem |
| RV8 Højst 3 aktive | OK: nr. 4 gav 400 |
| RV9 Rate limiting | OK: 21. forsøg på en time gav 429 |
| RV10 Ukendt id | OK: 404 for 999999, 0 og -1 |
| RV11 Anti-CSRF | OK: 400 uden token, intet gemt |
| RV12 Neutral logning | OK i koden: kun annonce-id og bruger-id |
| RV13 Dansk side | OK |
| RV14 Dobbeltklik | OK: 200 og 200 med samme id i API'et, og "Du har reserveret denne annonce" på andet klik i Web |
| RV15 Ejeren ser hvem | OK: "Reserveret af Bente Berg den 30. september 2026" |
| RV16 Kun ejer og den, der reserverede | OK: fremmed 404, ejeren uden reservation også 404, uden token 401. I Web ser fremmede og anonyme kun "Reserveret" |
| RV17 Kun navnet | OK: svaret har kun `reservedByName`, `createdAtUtc` og `isMine`, låst af en test |
| Slet konto med reservationer | OK efter rettelse: konto, profil og reservation slettet, annoncen bevaret |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| W1 | **Middel** | **En reservation kan ikke fortrydes.** En bruger kan holde op til 3 annoncer reserveret for altid, og ejeren kan ikke frigive dem. Det er en risiko for tilgængeligheden (A04), fordi tingene aldrig bliver givet væk. | Bekræftet | Kendt, "Annullér" er næste feature (beslutning 4) |
| W2 | Lav | **Dobbeltklik giver en forvirrende fejl.** Trykker samme bruger "Reservér" to gange (fx dobbeltklik eller tilbage-knappen), får andet kald "Annoncen er allerede reserveret", selvom det er brugerens egen reservation. Ingen sikkerhedsfejl, men brugeren kan tro, at det mislykkedes. | Bekræftet (koden) | **Rettet (RV14)**: brugerens egen aktive reservation er en succes, også når databasen afviser et samtidigt dobbeltklik. Afprøvet: to kald gav 200 og 200 med samme id og kun 1 reservation |
| W3 | Lav | Grænsen på 3 kan omgås med flere konti, fordi e-mailbekræftelse er slået fra i Development. | Bekræftet, kendt | Til drift |
| W4 | Lav | Ejeren kan ikke se, hvem der har reserveret, og der er ingen kontakt mellem brugerne. Tingen kan ikke hentes i praksis endnu. | Bekræftet, kendt | **Rettet (RV15-RV17)**: `GET /api/listings/{id}/reservation` giver ejeren navn og dato, den der reserverede "din reservation", og alle andre 404. Kontakt mellem brugerne er stadig senere |
| W9 | Lav | **Fundet under rettelsen af W2:** Andet klik i Web gav en rå 400-side ("Cannot submit the form 'reserve-listing' because no form on the page currently has that name"). Efter første klik tegnede siden ikke formularen, så Blazor kunne ikke finde den. API'ets rettelse nåede aldrig frem. | Bekræftet (afprøvet) | **Rettet**: formularen tegnes altid for indloggede på en annonce, kun knappen skjules. Afprøvet: andet klik viser "Du har reserveret denne annonce", og en fremmed, der klikker på en gammel side, får "Annoncen er allerede reserveret" i stedet for en fejlside |
| W5 | Info | Indeksets filter `[Status] = 1` er skrevet ind i migrationen. Hvis tallet for `Active` nogensinde ændres, skal indekset laves om med en ny migration. | Bekræftet | Ingen handling, dokumenteret |
| W6 | Info | **Godt:** Reglen "én aktiv reservation" håndhæves af databasen. Handlerens tjek giver den pæne besked, og indekset er den sikre garanti, også ved samtidige kald. | Bekræftet (afprøvet) | Ingen handling |
| W7 | Info | **Godt:** Mislykkede forsøg tæller også i rate limiting, så man ikke kan afprøve mange annoncer gratis. | Bekræftet | Ingen handling |
| W8 | Info | **Godt:** Web skjuler knappen, hvor det er åbenlyst, men serveren tjekker alt igen. Ejerens id sendes stadig ikke ud (S2), så siden kan ikke selv se, om man er ejer, og det er serveren, der afgør det. | Bekræftet | Ingen handling |

**Ikke fundet:** reservation i en andens navn, reservation uden login, CSRF, to aktive reservationer på samme annonce,
lækage af hvem der reserverede, XSS.

## Fejl fundet og rettet undervejs

| Hvad | Hvordan det blev fundet | Rettelse |
|---|---|---|
| "Slet konto" fejlede for brugere med reservationer, fordi fremmednøglen ikke kan have cascade | AI slettede en testbruger med reservation direkte i databasen i Infrastructure-laget | `DeletePersonalData.razor` bruger `IUserRepository.DeleteAsync`, som sletter reservationer først. Afprøvet |
| Skjult DI-afhængighed mellem Listings og Reservations | AI's egen gennemgang, da Alaa spurgte, om der var fejl | `TryAdd` i `AddListingInfrastructure` og to tests i `ListingInfrastructureTests` |

## Forslag til rettelse (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| W2, W4 | ~~Rettes~~ Rettet på Alaas ønske (RV14-RV17), og W9 fundet og rettet undervejs | Gjort |
| W1 | Byg "Annullér reservation" som næste feature | Næste feature |

## Vigtig lærdom (fag 1)
- **En databasebeslutning har følger andre steder.** Fremmednøglen uden cascade var nødvendig for SQL Server, men den
  ødelagde "Slet konto" i en helt anden del af appen. Det blev kun fundet, fordi AI prøvede at slette en bruger med en
  reservation, og ikke kun afprøvede selve reservationen.
- **En afprøvning skal vise, hvilken forsvarslinje der virkede.** Samtidighedstesten med to brugere bestod, men sagde
  ikke, om det var handlerens tjek eller databasens indeks, der stoppede nummer to. Testen blev gjort hårdere (10
  samtidige), og loggen viste, at det var indekset.
- **Testen kan ramme sine egne grænser:** En runde blev ugyldig, fordi testen selv ramte registreringens rate limit.
  Den blev ikke talt med.
- **En rettelse i ét lag er ikke nok (W9):** W2 var rettet og testet i Application og API, men i Web nåede andet klik
  aldrig frem til API'et. Det blev kun fundet, fordi rettelsen også blev afprøvet gennem Web, som en rigtig bruger.
- **Ikke alle røde tjek er fejl:** Ét Web-tjek fejlede, fordi navnet står med fed skrift (`<strong>`). Det blev
  undersøgt, før noget blev ændret, og det var testen, der var forkert.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| W1 kan ikke fortrydes | Næste feature | ... |
| W2 dobbeltklik | Rettet | ... |
| W4 ejeren ser hvem | Rettet | ... |
| W3 flere konti | Til drift | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
