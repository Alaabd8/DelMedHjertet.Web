# Gives væk og de tre valgfag

Oversigt over, hvor featuren Gives væk bruger de tre valgfag. Kravene står i [gives-vaek.md](gives-vaek.md), og
fundene i [gives-vaek-sikkerhed.md](gives-vaek-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Brugerhistorie først:** Alaas egne ord, "Se en liste over annoncer og åbne en annonces detaljer", blev formålet i
  specifikationen.
- **13 krav (GV1-GV13) med acceptkriterier** og en trusselsmodel, godkendt med fire beslutninger, før der blev skrevet
  kode.
- **Et bevidst og begrundet brud på et mønster:** `IListingRepository` fik en femte metode, som `IUserRepository` ikke
  har (ISP). Begrundelsen står i specifikationen og i koden.
- **Tests fra kravene:** 10 nye tests i `ListActiveListingsTests` (GV4, GV5, GV6, GV8). I alt 105 tests.
- **Lag for lag:** Application → Infrastructure (med migration) → API → Web, og hvert lag er markeret "Færdig" med
  resultatet af afprøvningen i specifikationen.
- **Ærligt:** GV7 kan først afprøves med flere statusser, og GV12 (tom liste) blev ikke afprøvet.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Serveren bestemmer sidestørrelsen, klienten kun sidetallet | GV4 | A04 |
| Ugyldige og ekstreme sidetal håndteres uden fejl og uden overflow | GV6 | A03 / A05 |
| Kun aktive annoncer | GV7 | A01 |
| Kun 5 felter pr. kort, låst af en test | GV8 | A01 / A02 |
| Rate limiting pr. IP i Web, adskilt fra login | GV9 | A04 |
| Tekst vises som tekst | GV10 | A03 |
| Generelle danske fejlbeskeder | GV11 | A05 / A09 |
| Databaseindeks, så listen ikke læser hele tabellen | GV13 | A04 |
| Loft på direkte kald til API'ets åbne visninger (300/min pr. IP) | R1 | A04 |

**Kendte begrænsninger:** Web deler API'ets kvote, så i drift bør kun Web kunne nå API'et (R1, løsning B). R3 (429 er
ren tekst) og R4 (IP bag proxy). Se `gives-vaek-sikkerhed.md`.

## Fag 1: AI som din digitale sikkerhedspartner
- **Lærdom fra Vis annonce blev til krav:** N2 (ingen rate limiting på visning) blev til GV4 og GV9 fra starten, og S6
  (tekst som tekst) blev til GV10.
- **AI tænkte arkitekturen igennem i specifikationen:** Rate limiting skulle ligge i Web, fordi API'et kun ser
  Web-serverens IP. Uden det havde alle besøgende delt én kvote.
- **AI fandt et hul i sin egen beslutning (R1):** Ved at afprøve API'et direkte viste det sig, at grænsen i Web kan
  omgås. Beslutningen var rigtig for siden, men overså den åbne indgang ved siden af.
- **Afprøvning mod den kørende app** for GV1-GV11 med midlertidige testannoncer, inklusive en `<script>`-titel.
- **Menneskelig vurdering (Alaa):** formulerede brugerhistorien, godkendte specifikationen og de fire beslutninger,
  stillede det kritiske spørgsmål om, hvorfor både Vis annonce og Gives væk er nødvendige, og afprøvede siden.

## Åbne punkter
1. ~~Afgør R1.~~ Rettet med løsning A og afprøvet. B (kun Web kan nå API'et) er et krav til drift.
2. Udfyld "Menneskelig vurdering" i `gives-vaek-sikkerhed.md` (og i de tidligere features).
