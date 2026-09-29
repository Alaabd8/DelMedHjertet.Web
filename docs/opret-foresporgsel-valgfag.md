# Opret forespørgsel og de tre valgfag

Oversigt over, hvor featuren Opret forespørgsel bruger de tre valgfag. Kravene står i
[opret-foresporgsel.md](opret-foresporgsel.md), og fundene i
[opret-foresporgsel-sikkerhed.md](opret-foresporgsel-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Afklaring før specifikation:** "Forespørgsel" kunne betyde to helt forskellige features (et "Søges"-opslag eller en
  anmodning om en annonce). AI spurgte i stedet for at gætte, og Alaa valgte "Søges"-opslag.
- **En arkitekturbeslutning i specifikationen:** A (samme `Listing` med en type) mod B (separat entitet), med fordele
  og ulemper. Alaa valgte A.
- **8 nye krav (F1-F8)**, og de 17 krav fra Opret annonce gælder uændret. Specifikationen viser, hvad der kan genbruges.
- **Tests fra kravene:** 10 nye tests (F2, F3, F5, F6), i alt 115. Eksisterende tests blev opdateret til typen.
- **Lag for lag:** Domain → Application → Infrastructure (med migration) → API → Web, hver med resultatet af
  afprøvningen skrevet ind i specifikationen.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Typen bestemmes af serveren ud fra adressen, aldrig af klienten | F2 | A01 / A04 |
| Typen kan ikke ændres efter oprettelse, ukendte typer afvises | F3 | A01 / A04 |
| Migration bevarer eksisterende data korrekt | F4 | A08 |
| Forespørgsler kan ikke dukke op under "Gives væk" | F6 | A01 |
| Fælles kvote for begge typer | F7 | A04 |
| Alle regler fra Opret annonce (login, token, ejer fra token, validering, antiforgery, tekst som tekst) | A1-A17 | A01-A09 |

**Kendte begrænsninger:** fælles detaljeadresse `/annoncer/{id}` (Q4), databasestandard på typen (Q2), og
forespørgsler kan endnu ikke findes i en liste (Q3).

## Fag 1: AI som din digitale sikkerhedspartner
- **AI spurgte i stedet for at gætte**, da ordet "forespørgsel" var tvetydigt.
- **AI fangede en farlig migration (Q1):** EF foreslog `defaultValue: 0`, som ville have skjult Alaas eksisterende
  annoncer. Den blev rettet til 1, før den blev kørt.
- **Designet gør sikkerheden svær at glemme:** Fordi forespørgsler genbruger formular, handler og detaljeside, gælder
  alle regler fra Opret annonce automatisk (Q7).
- **AI var ærlig om sine egne testfejl:** Tre testtjek slog forkert ud (titel-sammenfald, kodning af æ/ø, CSS-attribut).
  De blev undersøgt og rettet i testen, ikke i appen.
- **Menneskelig vurdering (Alaa):** valgte betydningen af "forespørgsel", valgte arkitektur A og de fire beslutninger,
  og afprøvede siden i browseren.

## Åbne punkter
1. Udfyld "Menneskelig vurdering" i `opret-foresporgsel-sikkerhed.md` (og i de tidligere features).
2. Næste feature: listen "Søges" på `/soeges`. `ListActiveListingsQueryHandler` kan genbruges med `ListingType.Wanted`.
