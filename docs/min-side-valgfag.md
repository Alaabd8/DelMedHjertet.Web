# Min side og de tre valgfag

Oversigt over, hvor featuren Min side bruger de tre valgfag. Kravene står i [min-side.md](min-side.md), og fundene i
[min-side-sikkerhed.md](min-side-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Fra skabelon til feature:** Alaa spurgte, hvorfor "Min side" fandtes, når den ikke var i MVP'en. Svaret var, at
  den var Microsofts skabelon og aldrig var specificeret. Den blev derfor bygget om som en rigtig feature med
  specifikation, krav og sikkerhedsgennemgang.
- **Fire brugerhistorier og 14 krav (MS1-MS14)** med fem beslutninger, godkendt før kode.
- **Genbrug planlagt i specifikationen:** `User.ChangeName` og `IUserRepository.UpdateAsync` fra Brugeroprettelse blev
  endelig brugt, og Domain skulle ikke ændres.
- **Tests fra kravene:** 19 nye tests (navn, Mine opslag, `IsMine`, ingen bruger-id i kommandoen). I alt 205.
- **Afsluttede åbne punkter fra tidligere features:** Y2 ("hvem fik tingen") og W8 ("Reservér" på egen annonce).

## Fag 3: Application Security

| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| `/api/me` uden bruger-id: IDOR er umulig | MS5, MS10 | A01 |
| Dataminimering: telefonnummer fjernet, ingen id'er eller e-mails ud | MS3, MS9 | A01 / A02 |
| Skift adgangskode kræver den nuværende og følger `PasswordRules` | MS6 | A07 |
| Andre sessioner udløber via sikkerhedsstemplet | MS7 | A07 |
| Slet konto kræver adgangskode og sletter alt (retten til at blive glemt) | MS8 | A01 / GDPR art. 17 |
| `isMine` uden at sende ejerens id ud | MS11 | A01 |
| Anti-CSRF og rate limiting på alle formularer | MS12, MS13 | A01 / A04 |
| Neutral logning | MS14 | A09 |
| Forkerte adgangskoder på Min side tæller i samme lockout som login | P1 (rettet) | A07 |
| Andre browsere logges ud senest 5 minutter efter skift af adgangskode eller log ud | P2 (rettet) | A07 |

**Kendte begrænsninger:** Mine opslag laver mange små databaseopslag (P3). P1 og P2 er rettet.

## Fag 1: AI som din digitale sikkerhedspartner
- **AI foreslog `/api/me` i stedet for `/api/users/{id}`**, så IDOR blev umulig i designet og ikke kun forbudt i koden.
- **AI fandt en ny angrebsvej (P1)** ved at spørge "hvor ellers tjekkes adgangskoden?" og afprøve det: 8 forkerte
  adgangskoder på Min side gav ingen lockout.
- **AI var ærlig om, hvad der ikke blev afprøvet:** MS7 for andre browsere står som "delvist", fordi stemplet først
  tjekkes efter 30 minutter.
- **AI afviste at kalde sit eget testuheld for en appfejl:** en linje i testen blev ikke skrevet ud på grund af
  PowerShells operatorrækkefølge. Tjekket blev kørt separat.
- **Menneskelig vurdering (Alaa):** stillede spørgsmålet, der startede featuren, godkendte specifikationen og de fem
  beslutninger, bad om grøn menu og om at fjerne det halvfærdige "Find ting nær dig" fra forsiden, og afprøvede siderne.

## Åbne punkter
1. ~~Afgør P1 og P2.~~ Begge rettet og afprøvet.
2. Udfyld "Menneskelig vurdering" i `min-side-sikkerhed.md` (og i de tidligere features).
