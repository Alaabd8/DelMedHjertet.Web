# Brugeroprettelse

## Flow og ansvar

Blazor sender POST /api/users via RegistrationApiClient. UsersController kalder
UserCommandHandler, som validerer input og opretter Domain.User. Handleren bruger
IUserRegistration; IdentityUserRegistration implementerer kontrakten med Identity
og EF Core. Konto og profil gemmes i én transaktion i samme database.

| Lag | Ansvar |
| --- | --- |
| Domain | User beskytter ID og navn. Ingen Identity- eller EF-afhængighed. |
| Application | UserCommandHandler koordinerer use casen. IUserRegistration er en lille kontrakt. |
| Infrastructure | Identity, hashing, database, transaktion og DI. |
| API | HTTP-input, status 201/400, generelle serverfejl og rate limiting. |
| Web | Formular, API-klient og eksisterende Identity-login/bekræftelsesflow. |

Application afhænger kun af Domain. Infrastructure implementerer Application-kontrakten.
API refererer til Application og Infrastructure for at samle applikationen.
Web beholder Infrastructure-referencen, fordi eksisterende login og kontosider
fortsat bruger server-side Identity. Kun selve brugeroprettelsen går gennem API'et.

SRP: hvert af disse ansvar er adskilt. DIP: handleren bruger et interface.
ISP: interfacet har kun én operation. OCP: en anden implementering kan injiceres.
LSP: enhver implementering skal overholde kontrakten, herunder atomisk lagring.
SOLID betyder ikke, at alle klasser skal have et interface.


## Regler i denne implementering

- Navn trimmes og skal indeholde 1–100 tegn.
- E-mail trimmes, valideres og må højst indeholde 256 tegn.
- Password er 8–128 tegn med mindst ét stort bogstav, ét lille bogstav og ét tal (`PasswordRules`) og ændres aldrig med Trim. 8 tegn er svagere end 12; til drift bør minimum hæves.
- E-mailbekræftelse er slået fra i Development (`Identity:RequireConfirmedAccount`) og skal være slået til i drift.
- Identity hasher password. Domain indeholder intet password eller hash.
- Identity normaliserer e-mail. Unikt databaseindeks beskytter også samtidige forsøg.
- API'et sender aldrig password eller hash tilbage.
- Rate limit er en enkel global grænse: 20 oprettelsesforsøg/minut pr. API-proces.
  Ved flere instanser eller offentlig drift skal begrænsningen tilpasses.
- Gentag password er formularvalidering; API'et modtager kun ét password.
- Grænserne er implementeringsvalg, ikke påståede skolekrav.

## Kør lokalt

1. Brug .NET 10 SDK og SQL Server/LocalDB.
2. Web og API skal have samme ConnectionStrings:DefaultConnection.
   Begge appsettings-filer har samme eksisterende lokale udviklingsdatabase.
   Brug user secrets eller miljøvariabler til andre forbindelser.
3. Stol på udviklingscertifikatet: `dotnet dev-certs https --trust`.
4. Installer dotnet-ef med en version, der matcher EF Core i projektet.
5. Kør fra solution-mappen:

```shell
dotnet ef database update --project DelMedHjertet.Infrastructure --startup-project DelMedHjertet.Web --context ApplicationDbContext
dotnet test DelMedHjertet.Test/DelMedHjertet.Test.csproj
```

Start derefter både API og Web med deres https-profiler i Visual Studio.
Web bruger Api:BaseUrl = https://localhost:7011/, som matcher API'ets launchSettings.
Åbn /Account/Register, og indtast navn, e-mail og password.

Migrationerne er flyttet til Infrastructure med deres oprindelige migrations-ID.
En ny migration tilføjer UserProfiles og et unikt EmailIndex.
Eksisterende konti får ikke automatisk en medlemsprofil. Hvis databasen allerede
indeholder dublerede normaliserede e-mails, stopper den nye migration; afklar
dubletterne manuelt før migrationen. Ingen eksisterende konti slettes af denne kode.

## Bekræftelse og afgrænsning

Blazor genbruger sit eksisterende Identity-flow til at sende bekræftelse efter
API-oprettelsen. I Development viser RegisterConfirmation et bekræftelseslink,
fordi IdentityNoOpEmailSender ikke sender mail. Linket vises ikke i Production.
Konfigurer en rigtig IEmailSender før offentlig brug.

Et direkte API-kald opretter en ubekræftet konto, men sender ikke mail.
Brug den eksisterende /Account/ResendEmailConfirmation-side for at sende igen;
automatisk mailafsendelse fra API'et er ikke del af denne implementering.
Mailafsendelse sker efter database-commit og indgår ikke i transaktionen.

De eksisterende eksterne login-skabeloner er ikke ændret til at oprette en
Domain.User. Denne feature dækker oprettelse med navn, e-mail og password.
En senere ekstern login-feature skal også oprette profilen.

## Bevidst kompromis: Web kender Infrastructure

Selve registreringen følger Onion-arkitekturen: Web sender navn, e-mail og password
til API'et, som kalder Application, som bruger Infrastructure.

Web-projektet refererer dog stadig til Infrastructure. Identity-siderne fra
skabelonen (`Components/Account`) og cookie-login bruger `UserManager` og
`SignInManager` direkte, og `Register.razor` bruger dem til at logge brugeren ind
efter oprettelsen.

Det er et bevidst valg. Hvis Web kun skulle kende Application og API, skulle login
også gå gennem API'et med et token (JWT). Det er for stort for denne feature.

Validering på siden er kun til komfort for brugeren. API'et og Application
validerer altid igen, fordi API'et også kan kaldes direkte.

Mulige forbedringer senere: fjern ubrugte skabelonsider, når login bygges, eller
skift til token-login via API'et.

## Kontrol

Testene dækker forretningsreglerne i Domain og Application med fakes:
navn, e-mail og adgangskode (`PasswordRules`), validering før noget gemmes,
trimning af navn og e-mail, og at adgangskoden bevares uændret.

Der er ingen automatiske tests af databasen, Identity-hashing, dubletafvisning
eller rollback ved fejl i profilskrivningen. De er kontrolleret manuelt mod den
lokale SQL Server: oprettelse, dublet-e-mail og at konto og profil oprettes
sammen. Samtidige kald og migrationer skal også kontrolleres lokalt.

GitHub Actions bygger hele solution og kører testene ved hver pull request.
