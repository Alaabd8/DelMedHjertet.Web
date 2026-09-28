# Vis annonce og de tre valgfag

Oversigt over, hvor featuren Vis annonce bruger de tre valgfag. Kravene står i [vis-annonce.md](vis-annonce.md), og
fundene i [vis-annonce-sikkerhed.md](vis-annonce-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Specifikation først:** `vis-annonce.md` med 9 krav (S1-S9), acceptkriterier og trusselsmodel blev godkendt, før der
  blev skrevet kode. Alaas tre beslutninger (navn vises, offentlig side, adressen) står med dato.
- **Afgrænsning holdt:** Listen "Gives væk" var bevidst ikke med. Da Alaa opdagede, at annoncer ikke vises under
  "Gives væk", blev det ikke bygget ind, men gemt til næste feature med egen specifikation.
- **Kun de lag, der ændres:** Domain og Infrastructure blev ikke rørt (bortset fra én DI-linje), fordi
  `GetByIdAsync` allerede fandtes. Der blev ikke opfundet kode for at have noget at vise i hvert lag.
- **Tests fra kravene:** 6 nye tests i `GetListingTests` (S2, S3, S5). I alt 95 tests.
- **Afprøvning pr. krav:** Tabellen i `vis-annonce-sikkerhed.md` viser resultatet for S1-S9.
- **Ærligt:** S4 (kun aktive annoncer) er i koden, men kan først testes, når reservation giver flere statusser.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Dataminimering: kun 7 felter sendes ud, låst af en test | S2 | A01 / A02 |
| Samme svar for ukendt, skjult og ugyldigt id | S3, S4, S5 | A01 |
| `int`-rute og afvisning af id ≤ 0 før databasen spørges | S5 | A03 |
| Brugerens tekst vises som tekst, linjeskift med CSS | S6 | A03 |
| Generelle danske fejlbeskeder, detaljer kun i loggen | S7 | A05 / A09 |
| Lukket som standard: `[Authorize]` på klassen, `[AllowAnonymous]` kun på `Get` | Beslutning 2 | A01 |

**Kendte begrænsninger:** Ingen rate limiting på visning (N2), som tages med i "Gives væk". N1 (status 200 på "findes
ikke") og N3 (navnet er offentligt uden besked) er rettet.

## Fag 1: AI som din digitale sikkerhedspartner
- **Lærdom fra Opret annonce blev til et krav:** Fund V5 ("husk aldrig `MarkupString`, når annoncer vises") blev til
  krav S6 og blev afprøvet med en rigtig `<script>`-annonce.
- **AI afprøvede mod den kørende app** og ikke kun ved kodelæsning (lærdommen fra Login, G1): S1-S8 blev afprøvet, også
  med API'et slukket.
- **AI fandt selv et problem under afprøvningen:** N1 (statuskode 200 på "findes ikke"), som ikke stod i
  specifikationen. AI's første rettelse virkede heller ikke (tom side), hvilket kun blev opdaget, fordi rettelsen
  blev afprøvet igen. Endnu et eksempel på, at en rettelse ikke er færdig, før den er afprøvet.
- **AI afsluttede åbne punkter fra forrige feature:** A9, A10 og V6 i Opret annonce blev afprøvet, så snart terminalen
  virkede igen, og cascade-sletningen (V4) blev bekræftet samtidig.
- **Menneskelig vurdering (Alaa):** godkendte specifikationen og de tre beslutninger og afprøvede S9 i browseren.
  Valg af rettelser skrives i `vis-annonce-sikkerhed.md`.

## Åbne punkter
1. ~~Afgør N1 og N3.~~ Rettet og afprøvet.
2. Udfyld "Menneskelig vurdering" i `vis-annonce-sikkerhed.md` og `opret-annonce-sikkerhed.md`.
3. Næste feature: "Gives væk" (liste). Tag N2 med som krav fra starten: sidevisning og rate limiting.
