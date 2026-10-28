# DelMedHjertet

En platform til at give ting gratis videre og efterlyse det, man mangler. Projektet bruger C#, .NET 10, Blazor, ASP.NET Core API, Identity, EF Core og SQL Server.

## Dokumentation

Start i [dokumentationsoversigten](docs/README.md). Her findes analyse, arkitektur, domænemodel, klassediagram og links til de eksisterende specifikationer og sikkerhedsvurderinger.

## Projekter

| Projekt | Ansvar |
|---|---|
| Domain | Entiteter og forretningsregler |
| Application | Use cases og kontrakter |
| Infrastructure | Databaseadgang, Identity og tekniske implementationer |
| API | HTTP-endpoints og adgangskontrol |
| Web | Blazor-brugergrænseflade |
| Test | Automatiske tests |

## Build og test

Fra repositoryets rod med .NET 10 SDK:

```sh
dotnet restore DelMedHjertet.Web.slnx
dotnet build DelMedHjertet.Web.slnx --no-restore --configuration Release
dotnet test DelMedHjertet.Test/DelMedHjertet.Test.csproj --no-build --configuration Release
```

Testkommandoen forudsætter, at build ovenfor er gennemført. Se [CI og test](docs/ci-og-test.md) for begrænsninger. Lokal kørsel kræver desuden korrekt database- og API-konfiguration; start med [brugeroprettelse](docs/brugeroprettelse.md) og [login](docs/login.md). Hemmeligheder og lokale adgangsoplysninger skal ikke ind i git.

## Arbejdsform

Beskriv krav og acceptkriterier, vurder sikkerhedsrisici, implementér en afgrænset ændring, og dokumentér resultatet af de faktisk udførte tests. AI-forslag skal vurderes fagligt. Dokumentation og kode opdateres sammen i en pull request.
