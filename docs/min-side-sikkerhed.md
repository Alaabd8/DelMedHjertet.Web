# Min side: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[min-side.md](min-side.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `UpdateNameCommandHandler`, `GetMyProfileQueryHandler`,
`ListMyListingsQueryHandler`, `GetListingQueryHandler`, `MeController`, `MyListingsController`, `MeApiClient`,
`ListingApiClient` og siderne under `Account/Pages/Manage`, og ved at afprøve API og Web mod den kørende app
2026-09-30 med testbrugere, som blev slettet bagefter. Alaas egne data blev ikke rørt. Fund er markeret som
**Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| MS1 Kræver login | OK: Web sender til login, API'et giver 401 |
| MS2 Dansk og enkel | OK: fire punkter, ingen engelske rester på de fire sider |
| MS3 Kun navn og e-mail | OK: telefonnummeret er fjernet |
| MS4 Ret navn | OK: trimmes og gemmes. Tomt og 101 tegn afvises |
| MS5 Kun eget navn | OK: et falsk `identityUserId` i JSON ændrede ingen anden bruger. Der findes ingen adresse med bruger-id |
| MS6 Skift adgangskode | OK: forkert nuværende giver dansk besked. Bagefter virker kun den nye. Se dog P1 |
| MS7 Andre sessioner | OK efter P2: to browsere logget ind, A skiftede adgangskode. Lige efter var begge stadig logget ind. Efter 5 minutter og 20 sekunder var A stadig logget ind (200), og B var sendt til login (302) |
| MS8 Slet konto | OK: advarsel, afviser forkert adgangskode, sletter konto, opslag og reservationer, logger ud. Se dog P1 |
| MS9 Mine opslag | OK: "Ledig", "Søges", "Reserveret af …", "Givet til …" (løser Y2) |
| MS10 Kun egne | OK: en anden brugers opslag kom aldrig med |
| MS11 Ingen "Reservér" på egen annonce | OK: væk på egne, stadig på andres. `isMine` var kun sand for ejeren |
| MS12 Anti-CSRF | OK: 400 uden token |
| MS13 Rate limiting | OK: Web 429 efter omkring 10 POST i minuttet, API 429 efter 20 navneændringer i timen |
| MS14 Neutral logning | OK i koden: kun bruger-id |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| P1 | **Middel** | **Forkerte adgangskoder på Min side tæller ikke i lockout.** "Skift adgangskode" (`ChangePasswordAsync`) og "Slet konto" (`CheckPasswordAsync`) øger ikke tælleren for forkerte forsøg, som login gør (L3/L4). Afprøvet: 8 forkerte adgangskoder gav tæller 0 og ingen lås. Den, der har en stjålet cookie, kan derfor gætte adgangskoden her i stedet for på login-siden. Rate limiting (10 i minuttet pr. IP) dæmper det, men giver stadig 14.400 forsøg i døgnet (A07). | Bekræftet (afprøvet) | **Rettet** på Alaas ønske: en fælles klasse `PasswordConfirmation` (Web/Components/Account) tjekker lås, tæller forkerte forsøg med `AccessFailedAsync` og nulstiller ved rigtig adgangskode. Bruges af både "Skift adgangskode" og "Slet konto". Afprøvet: 5 forkerte (skiftevis på de to sider) låste kontoen. Mens den var låst, blev også den rigtige adgangskode afvist på "Slet konto" og ved login. 2 forkerte og derefter den rigtige skiftede adgangskoden og nulstillede tælleren |
| P2 | Lav-middel | Efter skift af adgangskode logges **andre** browsere først ud ved næste tjek af sikkerhedsstemplet, som sker højst hvert 30. minut (samme indstilling som G5). En angriber med en stjålet cookie kan altså fortsætte i op til 30 minutter efter skiftet. | Bekræftet (koden) | **Rettet** på Alaas ønske: intervallet er sat ned til 5 minutter i både `SecurityStampValidatorOptions` og `IdentityRevalidatingAuthenticationStateProvider`, og testen `SecurityStampValidatorSettingsTests` låser den nye værdi. Afprøvet med to browsere: den anden blev logget ud efter godt 5 minutter, mens den, der skiftede, forblev logget ind. Gælder også log ud (G5) |
| P3 | Lav | "Mine opslag" laver op til 2 databaseopslag pr. opslag (reservation og navn), altså op til ca. 100 for 50 opslag (N+1). Det er uden betydning for en MVP og er begrænset af rate limiting og grænsen på 50. | Bekræftet (koden) | Accepteret |
| P4 | Lav | Siderne under Min side bruger stadig `UserManager` og `SignInManager` direkte (Web kender Infrastructure). Det er det kendte, bevidste kompromis fra Brugeroprettelse. | Bekræftet, kendt | Accepteret |
| P5 | Info | **Godt:** `/api/me` har intet bruger-id, og kommandoen `UpdateNameCommand` har kun `Name` (låst af en test). IDOR er umulig, ikke kun forbudt. | Bekræftet (afprøvet) | Ingen handling |
| P6 | Info | **Godt:** `isMine` fortæller kun den, der kigger, om det er dens egen annonce. Ejerens id sendes stadig ikke ud, og et ugyldigt token på den åbne side giver bare `isMine: false`. | Bekræftet (afprøvet) | Ingen handling |
| P7 | Info | **Godt:** Dataminimering: telefonnummeret er fjernet, og hverken profil, Mine opslag eller detaljer sender e-mail eller id'er ud. | Bekræftet | Ingen handling |
| P8 | Info | **Godt:** "Slet konto" rydder op i alt (konto, profil, opslag, reservationer), og den anden parts annonce bliver ledig igen. | Bekræftet (afprøvet) | Ingen handling |

**Ikke fundet:** adgang til andres profil eller opslag, CSRF, XSS i "Mine opslag", engelske tekster, persondata i
loggen.

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| P1, P2 | ~~Rettes~~ Rettet på Alaas ønske | Gjort |

## Vigtig lærdom (fag 1)
- **Samme adgangskode, to indgange:** Lockout blev bygget til login (L3), men adgangskoden kan også prøves på Min
  side. Det blev fundet, fordi AI spurgte "hvor ellers bliver adgangskoden tjekket?" og afprøvede det, i stedet for
  at gå ud fra, at lockout gælder overalt.
- **Sikkerhed gennem design:** `/api/me` gjorde IDOR umulig. Det er stærkere end et tjek, der kan glemmes.
- **Feltlåsen virkede igen:** Testen på `ListingDetails` fangede det nye felt `IsMine`, så det blev et bevidst valg.
- **Ærlig om huller:** MS7 for andre browsere kunne ikke afprøves med et interval på 30 minutter. Efter P2 blev
  intervallet 5 minutter, og så kunne det afprøves.
- **Testværktøjet kan narre:** Under afprøvningen af P1 meldte PowerShell "for mange omdirigeringer" ved et gyldigt
  skift af adgangskode. Da hvert skridt blev sporet manuelt, var der kun én omdirigering, og appen virkede. Konklusionen
  blev draget først efter sporingen.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| P1 lockout på Min side | Rettet | ... |
| P2 30 minutter | Rettet (5 minutter) | ... |
| P3 N+1 | Accepteret | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
