# Søges og de tre valgfag

Oversigt over, hvor featuren Søges bruger de tre valgfag. Kravene står i [soeges.md](soeges.md), og fundene i
[soeges-sikkerhed.md](soeges-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Samme brugerhistorie som Gives væk**, spejlet: "Se en liste over forespørgsler og åbne en forespørgsels detaljer."
- **Specifikationen viste genbruget på forhånd:** en tabel over, hvad der findes, og hvad der er nyt i hvert lag.
  Domain, Application og Infrastructure blev ikke rørt.
- **8 nye krav (SL1-SL8)**, og 9 krav fra Gives væk gælder uændret.
- **Ingen nye tests, og det er begrundet:** Der er ingen ny forretningslogik. Specifikationen siger det, i stedet for at
  lade det ligne en glemt test. Hullet det giver (T1), står i sikkerhedsgennemgangen.
- **Planlægning, der betalte sig:** I Opret forespørgsel blev listehandleren bevidst gjort generel (typen som argument),
  fordi "Søges" var næste feature. Derfor krævede denne feature kun et nyt endpoint og en fælles side.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Typen bestemmes af adressen, `?type=` ignoreres | SL3 | A01 / A04 |
| Kun den rigtige type på hver liste | SL2 | A01 |
| Loft på API'ets åbne liste | SL5 | A04 |
| Fælles kvote i Web for begge lister | SL6 | A04 |
| Alle regler fra Gives væk (12 pr. side, sidetal, kun 5 felter, tekst som tekst, ingen interne fejl) | GV2-GV13 | A01-A05 |

**Kendte begrænsninger:** Typevalget i controller og klient er ikke dækket af automatiske tests (T1), og API'et deler
én kvote (T2, R1). Se `soeges-sikkerhed.md`.

## Fag 1: AI som din digitale sikkerhedspartner
- **AI planlagte en feature frem:** Beslutningen om en generel listehandler i sidste feature gjorde denne feature lille,
  og alle sikkerhedsregler for listen gælder automatisk (T4).
- **AI pegede selv på svagheden ved genbrug (T1):** Når alt genbruges, er det sted, der vælger mellem varianterne, det
  farlige. Det er ikke testet automatisk og blev derfor afprøvet manuelt i både API og Web.
- **Afprøvning mod den kørende app** for SL1-SL8 (undtagen SL7), inklusive en `<script>`-titel og den fælles kvote.
- **Oprydning:** AI fjernede den ubrugte "På vej"-side og dens CSS i stedet for at lade død kode ligge (T5).
- **Menneskelig vurdering (Alaa):** godkendte specifikationen og de tre beslutninger og afprøvede siden i browseren.

## Åbne punkter
1. Udfyld "Menneskelig vurdering" i `soeges-sikkerhed.md` (og i de tidligere features).
2. Mulige næste features: filtrering på by og kategori (forsiden lover "Find ting nær dig"), "Mine opslag" på Min side,
   eller reservation.
