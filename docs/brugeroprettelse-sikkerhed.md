# Brugeroprettelse: trusselsmodel og AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security).
Se også [brugeroprettelse-valgfag.md](brugeroprettelse-valgfag.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse koden i `UsersController`, `Program.cs` (API og Web),
`UserCommandHandler`, `IdentityUserRegistration`, `DependencyInjection`, `RegistrationApiClient`, `Register.razor`
og `appsettings*.json`. Ingen af fundene er prøvet af som rigtige angreb, og status er markeret som
**Bekræftet** (set direkte i koden) eller **Sandsynligt** (følger af, hvordan biblioteket plejer at opføre sig).

## Trusselsmodel

**Hvad beskytter vi?** Adgangskoder, e-mails og navne (persondata), at kun rigtige personer kan oprette konti, og at
appen er tilgængelig.

**Aktører:** en anonym besøgende, en robot, en angriber der kalder API'et direkte (uden om Blazor-formularen), og en
angriber på netværket.

**Tillidsgrænser:** Browser → Web (Blazor) → API → Application → Infrastructure → SQL Server. API'et er åbent for
anonyme kald og kan nås direkte, så det må ikke stole på Web.

### STRIDE

| Trussel | Eksempel her | Nuværende forsvar | Rest-risiko |
|---|---|---|---|
| **S**poofing (udgive sig for en anden) | Oprette konto med en andens e-mail | Bekræftelsesmail i drift | Slået fra i Development; NoOp-afsender (kendt) |
| **T**ampering (ændre data) | Manipuleret JSON direkte til API'et | Validering i Application og Domain, EF Core parametre, transaktion | Lav |
| **R**epudiation (kan afvise handling) | Ingen kan spore, hvem der oprettede hvad | Kun fejllogning | Ingen audit-log over oprettelser (lav prioritet nu) |
| **I**nformation disclosure | Opregning af e-mails, lækage i fejl, persondata i log | Ens fejlbesked, 500 uden detaljer | Se fund F2, F3, F4 |
| **D**enial of service | Oversvømme registrering | Rate limit og 8 KB-grænse | Se fund F1 |
| **E**levation of privilege | Få adgang til andres data | Ingen roller endnu, kun oprettelse | Hører til Login og roller |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| F1 | Middel | Rate limit "registration" er ét fælles loft på 20 kald i minuttet for alle. Én robot kan bruge alle 20 og blokere rigtige brugere (DoS). Alle kald kommer desuden fra Web-serveren, så en IP-opdeling på API'et hjælper ikke uden videre. | Bekræftet (`Program.cs` i API) | Åben |
| F2 | Middel | `RegistrationApiClient` viser rå API-svar og `exception.Message` til brugeren ved uventede svar og fejl (fx serveradresse eller intern fejltekst). Det er informationslækage (A05/A09). | Bekræftet (`RegistrationApiClient.cs`) | **Rettet**: faste danske beskeder, detaljer logges |
| F3 | Lav-middel | Ved dublet-e-mail stopper Identity, før adgangskoden hashes, så svartiden kan afsløre, at e-mailen findes, selvom beskeden er ens. | Sandsynligt (ikke målt) | Åben |
| F4 | Lav | `UsersController` logger e-mailen ved uventede fejl. E-mail er persondata (A09). | Bekræftet (`UsersController.cs`) | **Rettet**: e-mail fjernet fra loggen |
| F5 | Lav | Ingen tjek mod almindelige eller kendte kodeord (fx `Password1`). Kompleksitetskrav alene er svage (A07). Maksimum 128 tegn forhindrer til gengæld hash-DoS. | Bekræftet | Åben, kan dokumenteres som bevidst |
| F6 | Lav | API'et har ikke `UseHsts`, og `AllowedHosts` er `*` i begge projekter. Det skal strammes før drift (A05). | Bekræftet | Åben, til produktion |
| F7 | Info | `docs/brugeroprettelse.md` (afsnittet "Kontrol") nævner databasetests med SQLite, rollback-test og at build ikke kunne køres. Testprojektet har ingen SQLite-tests, så teksten er forældet. | Bekræftet | **Rettet**: "Kontrol"-afsnittet passer nu til testene |
| F8 | Info | Sikker standard: `RequireConfirmedAccount` er `true`, hvis konfigurationen mangler. Kun Development slår det fra. | Bekræftet | Godt, ingen handling |
| F9 | Info | Connection string i `appsettings.json` er committet, men uden adgangskode (Windows-login). Ingen hemmeligheder er fundet i repositoryet. | Bekræftet | Godt, hold det sådan |

**Ikke fundet:** SQL injection (EF Core), XSS (Blazor koder output), CSRF (antiforgery i Web), password i klartekst
eller i `ToString`.

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| F2 | Vis kun faste, danske beskeder i `RegistrationApiClient` og log detaljerne i stedet | Lille |
| F4 | Fjern e-mailen fra logbeskeden | Lille |
| F7 | Ret "Kontrol"-afsnittet, så det passer til de 30 tests | Lille |
| F1 | Del loftet op (fx pr. IP med forwarded headers) eller flyt begrænsningen til Web | Middel, kræver et valg |
| F3, F5, F6 | Dokumentér som kendte begrænsninger, eller løs dem ved produktion/Login | Senere |

## Menneskelig vurdering
Udfyldes af Alaa: hvilke fund du vælger at rette, udskyde eller afvise, og hvorfor.

## Tilføjet senere: F10 (fundet under gennemgangen af Login)

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| F10 | Høj | Open redirect på registreringssiden: `/Account/Register?ReturnUrl=//evil.com` omdirigerer til `https://evil.com/`, og `?ReturnUrl=https://evil.com` giver en 500-fejl. Gennemgangen ovenfor fandt det ikke, fordi den stolede på skabelonens kommentar om, at omdirigeringer er beskyttet. Se G1 i `login-sikkerhed.md`. | Bekræftet (afprøvet) | **Rettet** (se G1) |
