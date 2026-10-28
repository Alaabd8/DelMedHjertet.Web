# Analyse

## Problem og mål

Brugere skal kunne give brugbare ting videre uden betaling og efterlyse ting, de mangler. DelMedHjertet skal gøre forskellen mellem tilbud og efterlysninger tydelig og understøtte en kontrolleret overdragelse. Analysen er udledt af projektets specifikationer og kode; den repræsenterer ikke gennemførte brugerinterviews.

## Aktører og behov

| Aktør | Behov |
|---|---|
| Besøgende | Se opslag og finde relevante ting |
| Bruger som giver | Oprette opslag og håndtere reservation og afhentning |
| Bruger som modtager | Reservere en ting og kunne annullere |
| Bruger som søger | Oprette en efterlysning |
| Admin | Moderere opslag og håndtere misbrug inden for de fastlagte rettigheder |

Giver og modtager er situationer, en bruger indgår i. Admin er en tildelt rolle, ikke en særskilt domæneentitet. Se [adminspecifikationen](admin.md).

## Centrale regler og sporbarhed

| Regel | Specifikation | Implementeringssted |
|---|---|---|
| Kun tilbud kan reserveres, aldrig eget opslag | [RV3–RV4](reserver-annonce.md) | Reservation.Create og ReserveListingCommandHandler |
| Højst én aktiv eller afhentet reservation pr. opslag | [Reservation](reserver-annonce.md), [afhentning](marker-som-afhentet.md) | ReservationConfiguration, filtreret unikt indeks |
| Ejer eller reserverende bruger kan annullere | [Annullering](annuller-reservation.md) | Reservation.Cancel |
| Kun ejer må markere afhentning | [Afhentning](marker-som-afhentet.md) | Reservation.MarkPickedUp |
| Admin kan fjerne opslag efter rollekontrol | [Admin](admin.md) | Application-kontrol og Listing.Remove; aktiv reservation kan annulleres af admin |

## Enkel trusselsmodel

Værdierne er konti, personoplysninger og korrekte opslag/reservationer. Tillidsgrænserne ligger mellem browser, Web, API og database. Input og ressource-id'er fra klienten skal kontrolleres; et login giver ikke ret til enhver handling.

| Risiko | Konsekvens | Kontrol eller undersøgelse |
|---|---|---|
| Uvedkommende ændrer en reservation | Ændring af en andens aftale | Identitet fra autentificeret kontekst og kontrol af ejer/deltager |
| To brugere reserverer samtidig | Dobbeltreservation | Databaseindeks og håndtering af konflikt |
| Manipulation af adminrolle | Uautoriseret moderation | Rollepolitik og frisk rollekontrol; se adminspecifikation |
| Automatiserede gentagne kald | Belastning og misbrug | Kvoter; vurder også scenarier med flere konti |
| AI foreslår utilstrækkelig validering | Fejl overses | Negative testscenarier og selvstændig kodegennemgang |

Grænsen på tre aktive reservationer kontrolleres ved optælling før indsættelse. Indekset pr. opslag beviser ikke, at denne brugergrænse også holder ved parallel reservation af forskellige opslag. Det er et særskilt testpunkt, ikke et bekræftet testresultat.

## Afgrænsning

Fokus er opslag, brugerfunktioner, reservationer og moderation. Betaling og en fuldt dokumenteret produktionsdrift indgår ikke i denne analyse. Løsningens aktuelle adfærd og historiske testresultater må holdes adskilt. Se [testplanen](ci-og-test.md) og de enkelte sikkerhedsvurderinger.
