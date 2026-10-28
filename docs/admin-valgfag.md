# Admin og de tre valgfag

Oversigt over, hvor featuren Admin bruger de tre valgfag. Kravene står i [admin.md](admin.md), og fundene i
[admin-sikkerhed.md](admin-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Et overset krav blev fundet af Alaa:** alle features var bygget til almindelige brugere, og ingen havde tænkt på,
  hvordan en admin logger ind. Featuren startede med modellering og ikke med kode.
- **Modellering før specifikation:** admin er en **rolle** på en bruger og ikke en entitet. Brugeren kommer først.
  Begrundelse: en rolle kan gives og fjernes, uden at brugeren skifter identitet (composition over inheritance), og
  admin har ingen egne data. Use case-diagrammet viser aktøren Admin, der arver fra aktøren Bruger.
- **Arkitekturen blev afklaret i specifikationen:** rollen bor i Infrastructure (Identity), håndhæves i API og
  Application (`IUserRoles`, Dependency Inversion), vises i Web og er ukendt for Domain. User secrets læses kun i den
  yderste ring (`Program.cs`, composition root).
- **Fem brugerhistorier, 18 krav (AD1-AD18) og ni beslutninger**, godkendt før kode. Spørgsmålene "hvem bestemmer,
  hvem bliver den første admin, og kan admin lave admins?" blev svaret i specifikationen.
- **Ét lag ad gangen med tests:** Domain (7 tests), Application (29), Infrastructure (8). I alt 249 tests.
- **Specifikationen blev ændret af sikkerhedsgennemgangen:** listen gik fra e-mails til konto-id'er (Q1), og AD10 blev
  udvidet til "Slet konto" på Min side (Q3). Ændringerne er skrevet ind i specifikationen med begrundelse.

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Ingen kan gøre sig selv til admin. Rollen gives kun fra konfigurationen | AD2, AD17 | A01 (privilege escalation) |
| Admin kan ikke lave admins, så en stjålet konto ikke kan beholde adgangen | AD2 | A01 (persistence) |
| To døre: politikken i API'et og et tjek i databasen i hver handler | AD3, AD4, AD5 | A01 (defense in depth) |
| Beskyttelse på hele controller-klassen og hele mappen `Pages/Admin` | AD3 | A01 |
| Konto-id'er i stedet for ubekræftede e-mails på admin-listen | Q1 (rettet) | A01 / A07 |
| Admin kan ikke slette sig selv eller andre admins, heller ikke via Min side | AD10, Q3 (rettet) | A04 |
| Dataminimering: ingen hash, stempel eller ejer-id i admin-listerne (feltlåse) | AD6, AD8 | A01 / A02 |
| Admin-session højst 1 time, nyt sikkerhedsstempel ved tab af rollen | AD13, AD17 | A07 |
| Bekræftelse, anti-CSRF og rate limiting (API 100 i timen, Web 10 i minuttet) | AD11, AD14, AD15 | A01 / A04 |
| Revisionslog med id'er og ingen e-mails, advarsel ved ukendt id | AD12, Q4 (rettet) | A09 |
| Listen ligger uden for koden (user secrets, Key Vault) | AD18 | A05 |

**Kendte begrænsninger (accepteret):** en gammel cookie kan åbne admin-siden i op til 5 minutter efter tab af rollen,
men API'et afviser alt (Q2). Revisionsloggen er appens log (Q5). Web starter ikke, hvis rollen ikke kan synkroniseres
(Q6). Ingen 2FA for admin.

## Fag 1: AI som din digitale sikkerhedspartner
- **AI forklarede designvalg, Alaa stillede spørgsmålene:** "Admin eller Owner som entitet, som i HGAPS?", "hvor ligger
  user secrets i arkitekturen?" og "hvordan defineres den første admin?" blev besvaret med begrundelse, før der blev
  skrevet kode.
- **AI fandt en svaghed i sit eget, godkendte design (Q1):** listen med e-mails gik ud fra, at en e-mail beviser, hvem
  man er. Appen bekræfter ikke e-mails. Fundet kom ved spørgsmålet "hvad nu hvis e-mailen på listen ikke har en konto?"
  og testens egen log ("1 e-mails uden konto").
- **Samme mønster som P1 blev genkendt (Q3):** reglen (AD10) var bygget på admin-siden, men handlingen kunne nås fra
  Min side.
- **Dybdeforsvaret blev bevist mod den kørende app:** et gyldigt token med falsk `role: Admin` gav 403, og en fjernet
  rolle virkede med det samme.
- **AI afprøvede uden at bruge Alaas hemmeligheder:** testene kørte med en midlertidig signeringsnøgle og testbrugere,
  som blev slettet bagefter.
- **AI var ærlig om testuheld:** tre fejl i testværktøjet (SQL-indstilling, forkert feltnavn, for få testdata) blev
  undersøgt og holdt adskilt fra appens opførsel.
- **AI opdagede en fejl i opsætningen:** appen havde siden 19. oktober brugt en anden database (LocalDB) end Alaas
  rigtige (ALAADM). Forbindelsen blev sat tilbage på Alaas ønske.
- **Menneskelig vurdering (Alaa):** opdagede, at admin manglede, godkendte specifikationen og de ni beslutninger, valgte
  at rette Q1, Q3 og Q4 og acceptere resten, og afprøvede admin-siderne med sine egne data.

## Åbne punkter
1. Udfyld "Menneskelig vurdering" i `admin-sikkerhed.md`.
2. Til produktion: 2FA for admin, revisionslog i egen tabel eller central log.
