# Redigér og slet egne opslag og de tre valgfag

Oversigt over, hvor featuren Redigér og slet egne opslag bruger de tre valgfag. Kravene står i
[rediger-slet-annonce.md](rediger-slet-annonce.md), og fundene i
[rediger-slet-annonce-sikkerhed.md](rediger-slet-annonce-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Featuren kom fra en begrænsning i specifikationen:** `opret-annonce.md` og `min-side.md` havde skrevet
  "redigering og sletning … kommer som egne features bagefter". Alaa opdagede, at det aldrig var blevet bygget.
- **Valget blev taget bevidst:** AI viste tre muligheder (kun dokumentere, kun slet, eller begge) med tid og risiko.
  Alaa valgte begge.
- **16 krav (RS1-RS16) og fem beslutninger** godkendt før kode, fx at Slet sletter rigtigt (retten til at blive
  glemt), mens admin kun skjuler (spor af en indgriben), og at et reserveret opslag ikke kan rettes ("lokkemad").
- **Tests fra kravene:** 8 Domain-tests, 24 Application-tests og 1 Infrastructure-test. To tests sammenligner
  svarene for et opslag, der findes, og et, der ikke gør, for at låse, at en fremmed ikke kan se forskel (RS2).
- **Lag for lag i alle fem lag**, med stop og forklaring efter hvert lag.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Kun ejeren. Alle andre får samme 404 (ingen IDOR og ingen lækage) | RS2, RS14 | A01 |
| Ejeren fra tokenet. Ejer, type og status findes ikke i kommandoen (ingen mass assignment) | RS1, RS3 | A01 / A08 |
| Samme validering som Opret, i Application og igen i Domain | RS4 | A03 / A04 |
| Reserveret opslag kan ikke rettes ("lokkemad") | RS5 | A04 |
| Opslag fjernet af admin kan hverken rettes eller slettes | RS9 | A01 / A09 |
| Bekræftelse i to trin og anti-CSRF | RS10, RS11 | A01 |
| Rate limiting pr. bruger og størrelsesgrænse | RS12, RS15 | A04 |
| Neutral logning | RS13 | A09 |
| Fejlhåndtering giver den rigtige statuskode uden detaljer (413 i stedet for 500) | K1 (rettet) | A05 |
| Samtidig reservation og sletning giver "findes ikke" (404) i stedet for 500 | K2 (rettet) | A04 |

**Kendte begrænsninger:** ingen besked til den, der
reserverede (K3), og et dobbeltklik på "Ja, slet" giver 404-siden (K4).

## Fag 1: AI som din digitale sikkerhedspartner
- **AI genbrugte lærdom fra tidligere features fra starten:** "samme regel, to indgange" blev til fælles klasser for
  ejerskab og validering, formularerne tegnes altid (W9), og samme 404 for "findes ikke" og "ikke dit" (AR4, AD4).
- **AI fandt en gammel fejl ved at afprøve kravet om størrelse (K1):** grænsen virkede, men svaret var 500. Fejlen
  fandtes også i Opret og registreringen. AI viste to muligheder, og Alaa valgte at rette den.
- **AI læste koden for samtidighed** og fandt, at en reservation i samme øjeblik som en sletning giver en generel fejl
  (K2), fordi kun det unikke indeks oversættes, ikke fremmednøglen. Det blev bagefter afprøvet med 30 samtidige
  runder: 28 gav 500, og ingen data gik tabt. Alaa valgte at rette det. Efter rettelsen gav 2 × 30 runder
  0 × 500. Undervejs dukkede et deadlock op, som også blev håndteret.
- **AI opdagede sin egen testfejl:** den første oprydning fejlede (`QUOTED_IDENTIFIER`). Det blev opdaget, fordi
  scriptet talte testbrugerne bagefter, og der blev ryddet op, før noget andet. Alaas egne data blev ikke rørt.
- **Menneskelig vurdering (Alaa):** valgte at bygge featuren, godkendte de fem beslutninger, valgte at rette K1 og
  afprøvede Web i browseren.

## Åbne punkter
1. Alaa beslutter K2-K5 og udfylder "Menneskelig vurdering" i `rediger-slet-annonce-sikkerhed.md`.
