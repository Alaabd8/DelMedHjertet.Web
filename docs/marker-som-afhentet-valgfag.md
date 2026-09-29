# Markér som afhentet og de tre valgfag

Oversigt over, hvor featuren Markér som afhentet bruger de tre valgfag. Kravene står i
[marker-som-afhentet.md](marker-som-afhentet.md), og fundene i
[marker-som-afhentet-sikkerhed.md](marker-som-afhentet-sikkerhed.md).

Featuren afslutter MVP'ens reservationsflow: **reservér → (annullér / frigiv) → markér som afhentet**.

## Fag 2: AI Specification Driven Development
- **14 krav (MA1-MA14) og seks beslutninger**, godkendt før kode. Arkitekturvalget (A: "givet væk" afgøres af
  reservationen, B: ny status på annoncen) står med fordele og ulemper.
- **Alaas spørgsmål blev til en beslutning:** "Skal annoncen slettes, når den er hentet?" førte til beslutning 6: gem
  i 6 måneder som dokumentation, og slet derefter automatisk af hensyn til GDPR. Begrundelsen står i specifikationen.
- **Tests fra kravene:** 6 Domain-tests, 13 Application-tests. I alt 186 tests.
- **Lag for lag i alle fem lag**, med resultatet af afprøvningen skrevet ind efter hvert lag.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Kun ejeren kan markere. Alle andre får samme 404 (ingen IDOR og ingen lækage) | MA2, MA3 | A01 |
| Reglen også i Domain (`Reservation.MarkPickedUp`) | MA2 | A01 / A04 |
| Databasens indeks forhindrer en ny reservation efter afhentning | MA6 | A04 |
| En afhentet reservation kan ikke annulleres | MA7 | A04 |
| Samtidighedstoken: "afhentet" og "annullér" kan ikke begge lykkes | MA8 | A04 |
| Historik bevares med tid (mod Repudiation) | MA4 | A09 |
| Anti-CSRF, fælles rate limiting, neutral logning | MA10, MA11, MA13 | A01 / A04 / A09 |
| GDPR: dokumentation gemmes i 6 måneder og slettes derefter (planlagt) | Beslutning 6 | Privatliv |

**Kendte begrænsninger:** Den automatiske sletning er ikke bygget (Y1), ingen kan se, hvem der fik tingen (Y2), og
"afhentet" kan ikke fortrydes (Y3).

## Fag 1: AI som din digitale sikkerhedspartner
- **AI anbefalede ikke at slette med det samme**, men at balancere integritet (bevis) og privatliv (slettefrist), med
  henvisning til GDPR. Alaa var enig.
- **Genbrug af tidligere sikkerhedsbeslutninger:** det filtrerede indeks og samtidighedstokenet fra X1 beskyttede også
  denne feature. MA8 krævede ingen ny kode, og det blev bevist med en samtidighedstest.
- **AI læste migrationen for risici**, både standardværdier og om det nye unikke indeks kunne laves med eksisterende data.
- **AI skrev et åbent GDPR-fund (Y1) ned**, selvom beslutningen var rigtig, fordi oprydningen ikke er bygget endnu.
- **Web virkede i første forsøg**, fordi lærdommen fra W9 blev brugt fra starten.
- **Menneskelig vurdering (Alaa):** godkendte specifikationen og de seks beslutninger, og stillede selv spørgsmålet om
  sletning, som blev til GDPR-beslutningen.

## Åbne punkter
1. Afgør Y2 og Y3 (små forbedringer).
2. Byg den automatiske oprydning efter 6 måneder (Y1) som en egen feature.
3. Udfyld "Menneskelig vurdering" i `marker-som-afhentet-sikkerhed.md` (og i de tidligere features).
