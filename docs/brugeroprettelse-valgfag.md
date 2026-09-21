# Brugeroprettelse og de tre valgfag

Oversigt over, hvor featuren Brugeroprettelse bruger de tre valgfag, og hvad der endnu mangler.
Teknikken er beskrevet i [brugeroprettelse.md](brugeroprettelse.md).

## Fag 2: AI Specification Driven Development

**Det vi har**
- En beskrivelse af flow, regler og afgrænsning i `brugeroprettelse.md`.
- Reglerne som kode: `PasswordRules` (8-128 tegn, stort og lille bogstav, tal), navn 1-100 tegn og e-mail højst 256 tegn.
- 30 automatiske tests af forretningsreglerne i Domain og Application (`UserTests`, `PasswordRulesTests`, `RegistrationTests`, `IdentityRegistrationTests`).
- Ét lag ad gangen: Domain, Application, Infrastructure, API og UI, med test og stop mellem lagene.

**Det vi ikke har gjort godt nok**
- Specifikationen blev skrevet sammen med koden og ikke først.
- Der er ingen nummererede krav og acceptkriterier, som testene kan knyttes til.

**Fra Login og frem:** Spec med acceptkriterier først, derefter tests, derefter kode.

## Fag 3: Application Security

| Kontrol | Hvor | OWASP Top 10 (2021) |
|---|---|---|
| Adgangskoden gemmes som hash af Identity, aldrig i klartekst | `IdentityUserRegistration` (`UserManager.CreateAsync`) | A02 Cryptographic Failures |
| Adgangskodekrav, 8-128 tegn med stort, lille og tal | `PasswordRules`, Identity-indstillinger i `DependencyInjection` | A07 Authentication Failures |
| Samme fejlbesked ved e-mail, der allerede findes | `IdentityUserRegistration` | A07 |
| Unikt indeks på e-mail, og dubletter ved samtidige kald fanges (SQL 2601/2627) | `DelMedHjertetDbContext`, `IdentityUserRegistration` | A04 Insecure Design |
| Konto og profil oprettes i én transaktion (alt eller intet) | `IdentityUserRegistration` | A04 |
| Rate limiting, 20 kald pr. minut, og størrelsesgrænse 8 KB | `Program.cs`, `UsersController` | A04 / A05 Security Misconfiguration |
| Ingen intern fejltekst i svar ved uventede fejl (500 uden detaljer) | `UsersController` | A05 / A09 |
| Validering flere steder: formular, API/Application og Domain | `Register.razor`, `UserCommandHandler`, `User` | A03 Injection / A04 |
| Databaseadgang med EF Core (parametriserede kald) | `UserRepository` | A03 |
| Anti-CSRF på formularer | `UseAntiforgery()` i Web | A01 Broken Access Control |
| `UserCommand` er en klasse, så adgangskoden ikke kommer med i `ToString` | `UserCommand` | A09 Logging Failures |
| Adgangskodefelterne nulstilles efter afsendelse | `Register.razor` | A02 |

**Kendte begrænsninger**
- E-mailbekræftelse er slået fra i Development, og e-mailafsenderen sender ingen mail (NoOp).
- Web-projektet kender Infrastructure. Det er et bevidst kompromis, som er beskrevet i `brugeroprettelse.md`.
- `UsersController` logger e-mailen ved uventede fejl. E-mail er en persondata, så det bør overvejes at fjerne den fra loggen.
- Samme fejlbesked ved dublet-e-mail forhindrer ikke opregning fuldt ud, fordi svartiden kan afsløre forskellen. Det er ikke undersøgt.
- Produktionsindstillinger (HTTPS, HSTS, konfiguration af hemmeligheder) er ikke gennemgået.
- Login, lockout og cookie-indstillinger hører til featuren Login.

## Fag 1: AI som din digitale sikkerhedspartner

**Hvad AI (Claude Code) har bidraget med**
- Har bygget og forklaret koden lag for lag.
- Har foreslået sikkerhedskontrollerne i tabellen ovenfor, fx rate limiting, størrelsesgrænse, ens fejlbesked, transaktion og 500-svar uden detaljer.
- Har fundet og rettet fejl undervejs, fx at password-reglen ikke passede med formularen.

**Menneskelig vurdering (Alaa)**
- Valgte 8 tegn i stedet for 12 som minimum.
- Bad om at gøre tempoet langsommere og gennemgå ét lag ad gangen.
- Valgte `IdentityUserId` som navn og fjernede `sealed` for ensartet kode.
- Valgte alle fire metoder i `IUserRepository` og at både profil og konto slettes.
- Valgte at beholde Web/Infrastructure-kompromiset (mulighed A).

**Det vi ikke har gjort endnu**
- Ingen trusselsmodel (fx STRIDE).
- Ingen struktureret sikkerhedsgennemgang af hele featuren med AI, hvor fund noteres som rettet eller afvist.

## Åbne punkter
1. Lav en kort trusselsmodel for registreringen.
2. Kør en AI-sikkerhedsgennemgang (`/security-review`), og noter fund, rettelser og afvisninger her.
3. Vurder e-mail i loggen og produktionsindstillinger.
4. Fra næste feature: spec med acceptkriterier og trusselsmodel først.
