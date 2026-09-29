# Annullér reservation og de tre valgfag

Oversigt over, hvor featuren Annullér reservation bruger de tre valgfag. Kravene står i
[annuller-reservation.md](annuller-reservation.md), og fundene i
[annuller-reservation-sikkerhed.md](annuller-reservation-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Featuren kom fra et fund:** W1 i Reservér annonce ("en reservation kan ikke fortrydes") blev til denne feature.
- **Alaas idé blev til et sikkerhedskrav:** At ejeren også kan annullere (mod reservationer "for sjov") er både en
  funktion og et forsvar mod misbrug (AR3, DoS i STRIDE).
- **12 krav (AR1-AR12) og fire beslutninger** godkendt før kode. En tvetydig beslutning ("jo, må gerne") blev skrevet
  ind med AI's tolkning og bekræftet af Alaa, før der blev bygget.
- **Tests fra kravene:** 6 Domain-tests, 10 Application-tests og 2 udvidede. I alt 167 tests. Én test sammenligner to
  svar direkte for at låse, at en fremmed ikke kan se forskel (AR4 = AR8).
- **Lag for lag i alle fem lag**, med resultatet af afprøvningen skrevet ind efter hvert lag.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Kun den, der reserverede, og ejeren. Alle andre får samme 404 (ingen IDOR og ingen lækage) | AR4, AR8 | A01 |
| Reglen også i Domain (`Reservation.Cancel`) | AR4 | A01 / A04 |
| Historik bevares med tid og rolle | AR6 | A09 (Repudiation) |
| Fælles rate limiting med reservation | AR10 | A04 |
| Anti-CSRF | AR9 | A01 |
| Neutral logning | AR11 | A09 |
| Ingen ny fremmednøgle (rolle i stedet for id), så sletning af konti ikke blokeres | Design | A04 / A08 |
| Optimistisk samtidighedskontrol: kun én af to samtidige annulleringer lykkes, så historikken er korrekt | X1 (rettet) | A04 / A09 |

**Kendte begrænsninger:** en frigivet person kan reservere igen (X2, bevidst), og der er ingen notifikationer (X3).
X1 er rettet.

## Fag 1: AI som din digitale sikkerhedspartner
- **AI genbrugte lærdom fra tidligere features fra starten:** rolle i stedet for id (efter "Slet konto"-fejlen),
  migration læst før kørsel (efter `defaultValue: 0`), build før `database update` (efter `--no-build`), formularen
  altid tegnet (efter W9) og afprøvning gennem Web. Web-laget virkede i første forsøg.
- **AI testede en samtidighedssituation, som specifikationen havde kaldt ufarlig**, og fandt X1: begge parter får
  "annulleret", og historikken kan blive forkert. Specifikationen havde ret i, at annoncen bliver ledig, men overså
  historikken. Rettet med et samtidighedstoken og afprøvet igen: 0 af 8 runder med to succeser, og historikken passede
  i 8 af 8.
- **To slags samtidighedskontrol i samme feature-område:** Ved oprettelse et unikt indeks (to rækker må ikke findes),
  ved opdatering et samtidighedstoken (en række må ikke ændres to gange). Begge lader databasen afgøre det.
- **AI skelnede mellem testfejl og appfejl:** en syntaksfejl i et script og en overskrevet variabel blev opdaget og
  kørt igen, før nogen konklusion blev draget. AI rørte ikke Alaas egne data under oprydningen.
- **Menneskelig vurdering (Alaa):** foreslog selv, at ejeren også skal kunne annullere, besluttede at en frigivet
  person må reservere igen, og godkendte specifikationen.

## Åbne punkter
1. ~~Afgør X1.~~ Rettet og afprøvet.
2. Udfyld "Menneskelig vurdering" i `annuller-reservation-sikkerhed.md` (og i de tidligere features).
3. Næste feature: **Markér som afhentet** (ejeren), som afslutter MVP'ens reservationsflow.
