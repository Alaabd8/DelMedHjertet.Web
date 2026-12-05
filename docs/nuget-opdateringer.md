# NuGet-opdateringer før merge

## Projektregel

NuGet-pakker skal holdes på nyeste stabile version, der er kompatibel med projektets target framework og øvrige afhængigheder. Før merge til master skal tilgængelige opdateringer kontrolleres og relevante opdateringer gennemføres. Preview- og prerelease-versioner bruges ikke automatisk. Et større versionsspring må ikke flettes alene fordi versionsnummeret er højere.

Hvis den nyeste stabile version kræver migration, skal ændringen gennemføres og testes, eller udsættelsen dokumenteres med begrundelse og opfølgning i pull requesten. AI må ikke stiltiende ignorere en opdatering.

## Automatisk opdagelse

[Dependabot-konfigurationen](../.github/dependabot.yml) scanner NuGet-afhængigheder fra repositoryets rod hver hverdag kl. 06.00, Europe/Copenhagen. Den opretter opdaterings-PR'er; beslægtede Microsoft-pakker grupperes for at understøtte konsistente versioner. Major-opdateringer er ikke ignoreret og kræver kompatibilitetsvurdering.

Konfigurationen skal først merges til standardbranchen, før den planlagte scanning er aktiv. Dependabot opdaterer via branches og pull requests, ikke direkte i master. Der er højst ti åbne versionsopdaterings-PR'er ad gangen; derfor er dette ikke en garanti for øjeblikkeligt opdaterede pakker.

## Før merge

1. Kontrollér tilgængelige stabile opdateringer og gennemgå Dependabot-PR'er.
2. Læs release notes og kontrollér .NET-kompatibilitet, især for Identity, EF Core og databaseprovider.
3. Opdatér sammenhørende pakker konsistent på tværs af projekterne.
4. Kør restore, Release-build og forretningslogiske tests via den eksisterende CI.
5. Afprøv berørte funktioner ved ændret adfærd; dokumentér faktisk resultat og eventuelle udsættelser.
6. Merge først efter beståede kontroller og gennemgang.

## Hvad er automatiseret, og hvad er en regel?

Dependabot foreslår opdateringer, og [Build and test](../.github/workflows/dotnet.yml) bygger og tester pull requests. Denne opsætning aktiverer ikke automatisk merge og blokerer ikke teknisk alle merges med forældede pakker.

For teknisk håndhævelse af grøn CI skal master have en branch rule/ruleset, der kræver pull request og statuschecket fra test-jobbet. Repositoryets branch protection er ikke ændret af denne PR. En grøn test alene beviser heller ikke, at alle pakker er nyeste version; versionskontrollen indgår i gennemgangen ovenfor.

Kilde til konfiguration: [GitHub Dependabot options reference](https://docs.github.com/en/code-security/reference/supply-chain-security/dependabot-options-reference).
