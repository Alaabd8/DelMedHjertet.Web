# Login og Log ud: specifikation

**Status:** GODKENDT af Alaa. Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `login-valgfag.md`.

## Formål
En bruger, der har oprettet en konto, kan logge ind med e-mail og adgangskode og logge ud igen.

## Afgrænsning
**Med:** log ind, log ud, sikker cookie, lockout, rate limiting, dansk login-side.

**Ikke med (bevidst):** "Husk mig", passkeys, 2FA, eksterne logins (Google m.fl.), "Glemt adgangskode" og "Send
bekræftelsesmail igen" (kræver en rigtig mailafsender). De fjernes fra login-siden, så den er enkel og kan forklares.
Min Side er en egen feature bagefter.

## Løsning i lagene
Cookie-login i Web med `SignInManager` (mulighed 1, se `brugeroprettelse.md`). Domain og Application ændres ikke.
Infrastructure får lockout-indstillinger (L3). Web får login-siden, cookie-indstillinger (L6), rate limiting (L5) og\nlog ud. Reglen for sikker eturnUrl (L7) ligger i Application (ReturnUrlRules), så den kan testes. API'et bruges ikke til login.

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| L1 | Bruger kan logge ind med e-mail og adgangskode | Gyldig e-mail og adgangskode giver adgang og sender brugeren til forsiden | A07 |
| L2 | Ens fejlbesked, uanset om e-mail eller adgangskode er forkert | Forkert e-mail og forkert adgangskode giver præcis samme tekst: "E-mail eller adgangskode er forkert." | A07 |
| L3 | Lockout mod gætning af adgangskoder | Efter 5 forkerte forsøg låses kontoen i 15 minutter. Under låsen afvises også den rigtige adgangskode | A07 |
| L4 | Forkerte forsøg tælles (lockoutOnFailure) | En forkert adgangskode øger tælleren. Et rigtigt login nulstiller den | A07 |
| L5 | Rate limiting på login | Mere end 10 forsøg i minuttet fra samme klient afvises med en besked | A04 |
| L6 | Sikker cookie | Cookien er `HttpOnly`, `Secure` (kun over HTTPS) og `SameSite=Lax`, og udløber efter 8 timer | A02 / A05 |
| L7 | Sikker omdirigering efter login | En `returnUrl` til et andet website (fx `https://evil.com`) ignoreres, og brugeren sendes til forsiden | A01 |
| L8 | Anti-CSRF på login og log ud | Formularen afvises uden gyldigt antiforgery-token | A01 |
| L9 | Log ud ugyldiggør sessionen | Efter log ud kan man ikke åbne en beskyttet side uden nyt login | A07 |
| L10 | Ingen følsomme data i logs | Loggen indeholder hverken adgangskode eller e-mail, kun neutrale beskeder | A09 |
| L11 | Dansk og enkel side | Kun felterne E-mail og Adgangskode (med Vis/Skjul), knappen "Log ind" og et link til "Opret konto" | Brugbarhed |

**Værdier til godkendelse:** 5 forsøg, 15 minutters lås, 10 forsøg i minuttet og 8 timers cookie er mine forslag. Ret
dem, hvis du vil have andre.

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar (krav) |
|---|---|---|
| **S**poofing | Gætte eller genbruge en adgangskode (brute force, credential stuffing) | L3, L4, L5 |
| **T**ampering | Ændre `returnUrl` til et ondsindet website | L7 |
| **R**epudiation | Ingen spor af mislykkede login | Neutral logning af mislykkede og låste forsøg (L10) |
| **I**nformation disclosure | Opregne hvilke e-mails der findes. Stjålet cookie via script | L2, L6 |
| **D**enial of service | Låse andres konti med bevidst forkerte forsøg | Kendt risiko ved lockout. Tidsbegrænset lås (15 min) og L5 |
| **E**levation of privilege | Bruge en session efter log ud, eller CSRF på log ud | L8, L9 |

**Kendt begrænsning:** Timing kan stadig afsløre, om en e-mail findes (svartid for hash). Det kan ikke helt fjernes
her, og det er ikke undersøgt (samme som F3 i `brugeroprettelse-sikkerhed.md`).

**Fund i den nuværende skabelon** (læst i `Login.razor`): `lockoutOnFailure` er `false`, så lockout tæller aldrig
(bryder L3 og L4). Der er en engelsk fejltekst, "Remember me", passkeys og eksterne logins.

## Test og kontrol
- **Automatisk (47 tests i alt):** lockout-indstillingerne (L3, LockoutSettingsTests) og reglen for returnUrl (L7, ReturnUrlRulesTests) og sikkerhedsstemplets tjek-interval (G5, SecurityStampValidatorSettingsTests).
- **Manuelt (skema udfyldes under afprøvning):** L1, L2, L4, L5, L7, L8, L9, L10.
- Login er kun Web og Identity, så der er ingen egen forretningslogik at teste med fakes. Det er en bevidst
  afgrænsning, i tråd med aftalen om kun at teste forretningslogik.

## Afprøvning mod kravene (AI-kørt mod lokal database, testkonti slettet bagefter)

| Krav | Resultat |
|---|---|
| L1 Login | OK: gyldigt login giver omdirigering og adgang til Min side |
| L2 Ens fejlbesked | OK: forkert adgangskode og ukendt e-mail giver samme tekst |
| L3 Lockout | OK: efter 5 forkerte afvises også den rigtige adgangskode ("Kontoen er midlertidigt låst") |
| L4 Forkerte forsøg tælles | OK (følger af L3). Nulstilling efter rigtigt login er ikke afprøvet |
| L5 Rate limiting | OK: forsøg over grænsen får 429 |
| L6 Cookie | Delvist: HttpOnly, Secure og SameSite er sat. 8 timers udløb er sat i koden, men ikke målt |
| L7 returnUrl | OK: https://evil.com ender på forsiden, /gives-vaek accepteres |
| L8 Anti-CSRF | OK: log ud uden token giver 400, med token 302 |
| L9 Log ud | OK: Min side kræver nyt login i samme browser. Sikkerhedsstemplet opdateres nu også ved log ud (G5): en kopieret cookie i en anden browser blev afvist senest 30 minutter efter log ud. Se begrænsning nedenfor |
| L10 Logs | Ikke afprøvet endnu (koden logger kun neutrale beskeder) |
| L11 Dansk side | Skal ses af Alaa i browseren |

**Kendte begrænsninger**
- **Kontolås afslører, at kontoen findes** (beskeden er anderledes end ved forkert adgangskode). Vi accepterer det, fordi en rigtig bruger ellers ikke ved, hvorfor login fejler.
- **Log ud (L9)** opdaterer nu sikkerhedsstemplet (G5, rettet). En kopieret cookie holder derfor ikke længere resten af de 8 timer efter log ud, men op til `ValidationInterval` (30 minutter), fordi stemplet kun tjekkes med det interval og ikke på hver eneste request. Fuld, øjeblikkelig ugyldiggørelse kræver en server-session — bevidst fravalgt (samme beslutning som i `login-sikkerhed.md`, G5).
- **Rate limiting** bruger klientens IP-adresse. Bag en proxy skal ForwardedHeaders sættes op, ellers deler alle samme grænse.
- **429-svaret** er en ren tekstside og ikke den pæne login-side.

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation.
2. Infrastructure: lockout-indstillinger, med test. (Færdig)
3. UI (Web): ny dansk login-side, log ud, rate limiting, `returnUrl`, med `lockoutOnFailure: true`.
4. Manuel afprøvning mod kravene, og AI-sikkerhedsgennemgang (`/security-review`), fund noteres.
5. Oversigt pr. fag i `login-valgfag.md`.

## Åbne beslutninger til Alaa
1. Er afgrænsningen i orden (uden "Husk mig", passkeys, 2FA, eksterne logins, "Glemt adgangskode")?
2. Passer værdierne i L3, L5 og L6?
3. Skal rate limiting ligge i Web (min anbefaling, fordi login sker der) og ikke i API'et?

