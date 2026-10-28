# Admin: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[admin.md](admin.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Listing.Remove`, `Reservation.CancelByAdmin`, de fire
admin-handlere, `IdentityUserRoles`, `AdminRolePlan`, `AdminRoleSync`, `AdminUserQueries`, `AdminListingQueries`,
`AdminListingsController`, `AdminUsersController`, API'ets `Program.cs`, `ApiTokenIssuer`, `AdminApiClient`,
`AdminSession`, Web's `Program.cs`, admin-siderne og `DeletePersonalData.razor`, og ved at afprøve API og Web mod den
kørende app 2026-10-28 på testporte med en midlertidig signeringsnøgle (ikke de rigtige user secrets) og testbrugere
på `@admintest.local`, som blev slettet bagefter sammen med rollen. Alaas egne data blev ikke rørt. Fund er markeret
som **Bekræftet** (set i koden eller afprøvet) eller **Sandsynligt**.

## Afprøvning mod kravene

| Krav | Resultat |
|---|---|
| AD1 Samme login | OK: admin loggede ind på `/Account/Login`. Der findes ingen anden login |
| AD2 Ingen kan gøre sig selv til admin | OK i appen: ingen kode læser en rolle fra brugeren, og der findes ingen side eller API til roller. Q1 (en e-mail på listen gav rollen til den, der oprettede kontoen) er rettet med konto-id'er |
| AD3 Kun admin kommer ind | OK: anonym gav login (Web) og 401 (API). Almindelig bruger gav "Ingen adgang" (Web) og 403 (API) |
| AD4 Handleren tjekker selv | OK: **en almindelig bruger med falsk `role: Admin` i et gyldigt token fik 403** på liste, fjern og slet |
| AD5 Fjernet rolle virker med det samme | OK i API'et: rollen fjernet i databasen gav 403 med samme token. Se Q2 for Web |
| AD6 Se alle opslag | OK: titel, type, by, ejer, dato og status, 20 pr. side |
| AD7 Fjern opslag | OK: status Fjernet, aktiv reservation annulleret med `CancelledBy = 3`, afhentet reservation uændret, væk fra lister og detaljer, kan ikke reserveres, "Fjernet af admin" på Mine opslag |
| AD8 Se brugere | OK: kun `id, name, email, listingCount, isAdmin`. Intet hash eller stempel |
| AD9 Slet bruger | OK: konto, profil og reservationer slettet |
| AD10 Ikke sig selv eller anden admin | OK på admin-siden: 409 med dansk besked, også med forfalsket POST. Q3 ("Slet konto" på Min side virkede for admin) er rettet |
| AD11 Bekræftelse | OK: "Ja, fjern" og "Ja, slet" |
| AD12 Revisionslog | OK: admins id og opslags- eller bruger-id. Ingen e-mails i nogen log |
| AD13 Kortere session | OK: med en grænse på 1 minut var admin logget ud efter 75 sekunder, almindelig bruger stadig logget ind |
| AD14 Anti-CSRF | OK: 400 uden token |
| AD15 Rate limiting | OK: API 100 × 200 og 1 × 429. Web 429 efter den delte kvote på 10 i minuttet |
| AD16 Dansk | OK: alle sider, beskeder og "Ingen adgang" |
| AD17 Listen bestemmer alt | OK: rollen oprettet, to fik den, en e-mail uden konto blev ignoreret, og admin2 mistede rollen, da e-mailen blev fjernet fra listen |
| AD18 Listen uden for koden | OK: læses kun i Web's `Program.cs`, står ikke i `appsettings.json` |

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| Q1 | **Middel-høj** | **Rollen følger e-mailen, men e-mailen er aldrig bekræftet.** `AdminRoleSync` giver rollen til den konto, der *har* e-mailen, og appen kan ikke sende mails (`IdentityNoOpEmailSender`), så ingen e-mail bekræftes. Står en e-mail på listen uden en konto (fx fordi ejeren skrev den på listen først, eller fordi admin har slettet sin konto, se Q3), kan **hvem som helst oprette en konto med den e-mail og blive admin ved næste genstart**. Afprøvet: testkonti oprettet uden bekræftet e-mail fik rollen, og en e-mail på listen uden konto blev kun talt i loggen (A01, A07). | Bekræftet (afprøvet) | **Rettet** på Alaas ønske: listen hedder `Admin:UserIds` og indeholder kontoens id (`IdentityUserId`). `AdminRoleSync` slår op med `FindByIdAsync`. Afprøvet: en angribers konto med en e-mail på den gamle liste `Admin:Emails` fik ingen rolle, og admin1 fik den gennem sit id |
| Q2 | Lav | Når en admin mister rollen, kan den gamle cookie stadig **åbne** admin-siderne, indtil stempel-tjekket kommer (højst 5 minutter), fordi Web læser rollen fra cookien. Afprøvet: siden åbnede, men API'et afviste hentningen, så intet kunne ses eller ændres. | Bekræftet (afprøvet) | Accepteret på Alaas ønske. Dybdeforsvaret i API'et virker |
| Q3 | Middel | **Admin kan slette sin egen konto under Min side** ("Slet konto"), selvom admin-siden forhindrer det (AD10). Den sidste admin kan altså forsvinde, og e-mailen står stadig på listen uden en konto, hvilket åbner Q1. | Bekræftet (koden) | **Rettet** på Alaas ønske: "Slet konto" spørger databasen om rollen, viser en dansk besked og ingen knap for admins, og afviser en POST, før adgangskoden tjekkes. Afprøvet: en forfalsket POST med den rigtige adgangskode slettede intet og talte ikke i lockout. En almindelig bruger ser stadig knappen |
| Q4 | Lav | Rollen gives kun ved opstart. En e-mail uden konto giver ingen advarsel, kun et tal i en informationslinje, så ejeren opdager det ikke nødvendigvis. | Bekræftet (afprøvet) | **Rettet** på Alaas ønske: et id uden konto giver en advarsel (`warn`) med antallet, uden selve id'erne. Afprøvet med et tilfældigt id |
| Q5 | Lav | Revisionsloggen er appens almindelige log. Den kan slettes eller ændres af den, der har adgang til serveren, og den gemmes ikke ud over konsollen. | Bekræftet, kendt | Accepteret på Alaas ønske i MVP. Til produktion: egen tabel eller central log |
| Q6 | Lav | Kan rollen ikke synkroniseres (fx databasen er nede), starter Web ikke. Integritet vægtes over tilgængelighed. | Bekræftet (koden) | Accepteret på Alaas ønske: bedre end at køre med forkerte admins |
| Q7 | Info | **Godt:** et token med falsk `role: Admin` giver intet, fordi hver handler spørger databasen (AD4). To døre: politikken i API'et og handleren. | Bekræftet (afprøvet) | Ingen handling |
| Q8 | Info | **Godt:** politik og rate limiting står på hele controller-klassen, og rollen kræves for hele mappen `Pages/Admin`. Et nyt endpoint eller en ny side kan ikke glemme det. | Bekræftet (koden) | Ingen handling |
| Q9 | Info | **Godt:** admin kan ikke lave admins. En stjålet admin-konto kan ikke give angriberens egen konto rollen (persistence), og den mister adgangen efter højst 1 time. | Bekræftet (afprøvet) | Ingen handling |
| Q10 | Info | **Godt:** login-tidspunktet til AD13 ligger i cookien, som er krypteret og signeret af Data Protection, så det kan ikke ændres af brugeren. En admin-cookie uden tidspunkt regnes som udløbet. | Bekræftet (koden) | Ingen handling |

**Ikke fundet:** adgang for almindelige brugere, CSRF, XSS i titler eller navne på admin-siderne, hash eller
sikkerhedsstempel i svarene, e-mails i loggen, ændring af tilstand med GET (`?fjern=` og `?slet=` viser kun
bekræftelsen).

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| Q1, Q3, Q4 | ~~Rettes~~ Rettet og afprøvet på Alaas ønske | Gjort |
| Q2, Q5, Q6 | Accepteret på Alaas ønske | Ingen |

## Vigtig lærdom (fag 1)
- **Designet var rigtigt, men forudsætningen var forkert.** "Listen bestemmer alt" var godkendt og virker. Men den
  gik ud fra, at en e-mail beviser, hvem man er. Det gør den kun, hvis e-mailen er bekræftet, og appen kan ikke sende
  mails. Fundet kom, fordi AI spurgte "hvad nu hvis e-mailen på listen ikke har en konto endnu?" og så på testens egen
  log, hvor en e-mail uden konto stod som "1 e-mails uden konto".
- **Samme regel, to indgange (igen):** AD10 blev bygget på admin-siden, men "Slet konto" på Min side er en anden vej
  til samme handling. Det er samme mønster som P1 (lockout på login, men ikke på Min side).
- **Dybdeforsvaret blev bevist, ikke kun påstået:** testen med et falsk `role`-claim og testen med en fjernet rolle
  viser, at den anden dør (handleren) holder, selvom den første (token eller cookie) er narret eller forældet.
- **Testværktøjet kan narre (igen):** tre uheld i testene (manglende `QUOTED_IDENTIFIER`, `id` i stedet for
  `listingId`, og for få testdata til side 2). Alle blev undersøgt og fundet i testværktøjet, ikke i appen.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| Q1 rollen følger en ubekræftet e-mail | Rettet (konto-id'er) | ... |
| Q2 gammel cookie åbner siden i op til 5 min | Accepteret | ... |
| Q3 admin kan slette sin egen konto | Rettet | ... |
| Q4 ingen advarsel ved id uden konto | Rettet | ... |
| Q5 revisionslog i appens log | Accepteret | ... |
| Q6 Web starter ikke uden synkronisering | Accepteret | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
