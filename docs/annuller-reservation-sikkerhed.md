# Annullér reservation: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[annuller-reservation.md](annuller-reservation.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Reservation.Cancel`, `CancelReservationCommandHandler`,
`ReservationConfiguration`, migrationen `AddReservationCancellation`, `ReservationsController`,
`ReservationApiClient` og `ListingDetailsPage.razor`, og ved at afprøve database, API og Web mod den kørende app
2026-09-30 med testbrugere, som blev slettet bagefter. Alaas egne data (fx en reservation af "Glas") blev ikke rørt.
Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| AR1 Kun indloggede | OK: 401 uden token, ingen knap uden login |
| AR2 Den, der reserverede | OK: API og Web, rollen `Reserver` gemt |
| AR3 Ejeren | OK: API og Web ("Frigiv annoncen"), rollen `Owner` gemt |
| AR4 Alle andre | OK: 404 i API'et, **byte for byte samme svar** som "ingen reservation". En fremmed, der sender formularen i Web, får den venlige besked, og reservationen er stadig aktiv |
| AR5 Ledig igen | OK: tilbage på "Gives væk", og samme person kunne reservere igen (beslutning 2) |
| AR6 Historik | OK: rækken bevares med status, tid og rolle. Se dog X1 |
| AR7 Frigiver kvoten | OK: efter én annullering blev en fjerde reservation tilladt |
| AR8 Intet at annullere | OK: 404 og dansk besked i API'et. Dobbeltklik i Web gav den venlige besked, ingen rå fejlside |
| AR9 Anti-CSRF | OK: 400 uden token, intet ændret |
| AR10 Fælles kvote | OK: 20 skiftevis reservationer og annulleringer, nr. 21 gav 429 |
| AR11 Neutral logning | OK i koden: annonce-id, rolle og bruger-id |
| AR12 Dansk side | OK: hver person ser kun sin egen knap |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| X1 | Lav-middel | **Samtidig annullering fra begge parter.** Trykker ejeren og den, der reserverede, annullér på samme tid, læser begge reservationen som aktiv, og begge gemmer. Begge får "annulleret" (200), og den, der gemmer sidst, overskriver rollen og tidspunktet. Annoncen bliver korrekt ledig, men historikken (AR6) kan vise den forkerte person (Repudiation, A04/A09). Afprøvet: i 6 af 8 runder fik begge 200. | Bekræftet (afprøvet) | **Rettet** på Alaas ønske: `Status` er et samtidighedstoken (`IsConcurrencyToken()`), så EF kun gemmer, hvis status stadig er aktiv. `ReservationRepository.UpdateAsync` oversætter EF's samtidighedsfejl til `ReservationChangedException` (defineret i Application), og handleren svarer "Der er ingen aktiv reservation". Ingen migration, fordi skemaet er uændret. Afprøvet igen, 8 runder: **0 runder med to × 200**, og i **8 af 8** passede den gemte rolle til den, der faktisk fik 200. Ny test `OtherPartyCancelledAtTheSameTimeGivesNotFound` |
| X2 | Lav | Den, som ejeren har frigivet, kan reservere igen med det samme (beslutning 2). En drillepind kan gentage det, men kun 20 gange i timen, og ejeren kan frigive igen. | Bekræftet, bevidst | Accepteret (beslutning 2) |
| X3 | Lav | Ingen notifikation. Den, der reserverede, opdager først, at ejeren har frigivet, når siden åbnes. | Bekræftet, kendt | Senere |
| X4 | Info | Annuller-formularen tegnes for alle indloggede på alle annoncer (for at undgå W9). En bruger kan derfor sende den på en annonce uden reservation, men får kun den venlige 404-besked, og forsøget tæller i kvoten. | Bekræftet | Ingen handling |
| X5 | Info | **Godt:** "Ikke din" og "ingen reservation" giver samme svar, låst af en test, der sammenligner de to svar direkte. | Bekræftet | Ingen handling |
| X6 | Info | **Godt:** Rollen i stedet for et bruger-id gav ingen ny fremmednøgle, så "Slet konto" er ikke påvirket (lærdom fra Reservér annonce). | Bekræftet | Ingen handling |
| X7 | Info | **Godt:** Historikken slettes aldrig, og det filtrerede indeks gør, at annoncen alligevel kan reserveres igen. | Bekræftet | Ingen handling |

**Ikke fundet:** annullering af andres reservationer (IDOR), annullering uden login, CSRF, lækage af om en reservation
findes, rå fejlsider ved dobbeltklik.

## Forslag til rettelse (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| X1 | ~~Gør `Status` til et samtidighedstoken.~~ Rettet og afprøvet | Gjort |

## Vigtig lærdom (fag 1)
- **Samtidighed findes også ved opdatering, ikke kun ved oprettelse.** Reservér annonce blev beskyttet mod to samtidige
  reservationer. Annullering havde samme type problem, men med to forskellige roller. Det blev fundet, fordi AI
  bevidst afprøvede "hvad hvis begge trykker samtidig" før gennemgangen, i stedet for kun at læse koden.
- **Lærdom genbrugt fra starten:** rollen i stedet for et id (ingen fremmednøgle), migrationen læst før kørsel, build
  før `database update`, formularen altid tegnet (W9), og afprøvning gennem Web. Web-laget virkede i første forsøg.
- **Testuheld, ikke appfejl:** en syntaksfejl i et testscript (stoppet før kørsel) og en overskrevet variabel (`$l` og
  `$L`). Begge blev opdaget og kørt igen, og de står i specifikationen.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| X1 samtidig annullering | Rettet | ... |
| X2 kan reservere igen | Accepteret (beslutning 2) | ... |
| X3 ingen notifikation | Senere | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
