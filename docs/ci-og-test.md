# GitHub Actions og test

## Eksisterende workflow

[Build and test](../.github/workflows/dotnet.yml) kører ved pull requests og push til master eller feature/user-registration. På ubuntu-latest installeres .NET 10 SDK, hvorefter løsningen restores, bygges i Release og testprojektet køres med --no-build. Build-trinnet umiddelbart før sikrer, at testene bruger den byggede kode.

Workflowet er bevaret uændret. Se [Actions](https://github.com/Alaabd8/DelMedHjertet.Web/actions) for den konkrete kørsels status og logs. En grøn kørsel er ikke dokumentation for manuel browserafprøvning eller en fuldstændig sikkerhedsaudit.

## Testniveauer og evidens

Automatiske tests skal følge repositoryets instruktion om fokus på forretningslogik. Manuel systemafprøvning supplerer dem med det samlede forløb i Web, API og database. Tilføj ikke testresultater, der kun er forventninger.

| Scenarie | Forventning | Status for denne dokumentationsændring |
|---|---|---|
| Eget opslag reserveres | Afvisning uden ny reservation | Ikke kørt |
| To brugere reserverer samme opslag samtidigt | Højst én aktiv reservation | Ikke kørt |
| Gentaget reservation fra samme bruger | Samme reservation, ingen dublet | Ikke kørt |
| Fremmed bruger forsøger annullering | Afvises | Ikke kørt |
| Ejer markerer afhentning | Afsluttes, kan ikke reserveres igen | Ikke kørt |
| Bruger forsøger adminhandling | Afvises | Ikke kørt |
| Flere opslag reserveres parallelt af samme bruger | Grænsen på tre undersøges | Ikke kørt |

Brug testkonti og registrér commit, dato, miljø, handling, forventning og faktisk resultat. De enkelte funktionsdokumenter indeholder historiske afprøvninger; de skal ikke forveksles med en ny kørsel på den aktuelle kode.

## NuGet før merge

Se [NuGet-opdateringspolitikken](nuget-opdateringer.md). Dependabot foreslår opdateringer på hverdage. Opdaterings-PR'er bygges og testes af det eksisterende workflow. Major-opdateringer skal vurderes for kompatibilitet, og udsættelser skal begrundes. Automatisk merge og branch protection aktiveres ikke af konfigurationen.
