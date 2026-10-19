# Afhængigheder: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security, OWASP A06 Vulnerable and Outdated
Components). Det er ikke en feature, men en rettelse af pakker, som alle features bruger.

Gennemgangen er lavet af AI (Claude Code) 2026-10-19 på Alaas nye bærbar. Build viste advarslen NU1903. Fundet er
tjekket med `dotnet list package --vulnerable --include-transitive`, `dotnet nuget why`, pakkernes nuspec-filer på
nuget.org og GitHubs advisory-database.

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| D1 | **Høj** | **Sårbar pakke `System.Security.Cryptography.Pkcs` 9.0.11** i API, Web, Infrastructure og Test. To kendte Denial of Service-sårbarheder: GHSA-846f-f764-76mx (CVE-2026-84008, høj) og GHSA-2fmv-rv2c-59x7 (CVE-2026-70162, middel). Rettet i 10.0.13. Pakken er ikke valgt af os, men kommer indirekte: `EntityFrameworkCore.SqlServer` → `Microsoft.Data.SqlClient 6.1.6` → `Pkcs 9.0.11` (A06). | Bekræftet | **Rettet**: direkte reference til `Pkcs` 10.0.13 i `DelMedHjertet.Infrastructure.csproj` med en kommentar. Den gælder også API, Web og Test, fordi de bygger på Infrastructure, og NuGet vælger den nærmeste version |
| D2 | Lav | Microsoft-pakkerne var på 10.0.11/10.0.12, mens den installerede runtime er 10.0.13. | Bekræftet | **Rettet**: opdateret til 10.0.13 (kun patch-versioner). Testpakkerne og `JsonWebTokens` er ikke rørt |
| D3 | Info | Sårbarhederne blev offentliggjort 2026-10-13, efter sidste build 2026-09-30. Koden var ikke ændret, men listen over kendte sårbarheder var. Pakker skal derfor tjekkes løbende og ikke kun, når koden ændres. | Bekræftet | Tjek med `dotnet list package --vulnerable` før hver aflevering og hver pull request |

## Afprøvning efter rettelsen

| Tjek | Resultat |
|---|---|
| `dotnet list package --vulnerable --include-transitive` | Ingen sårbare pakker i alle seks projekter |
| `dotnet nuget why` (Web) | `Pkcs` løses til 10.0.13 alle steder |
| Build | 0 fejl, 0 advarsler (før: 16 advarsler) |
| Tests | 205 af 205 består |
| `has-pending-model-changes` | Ingen ændringer, ingen ny migration |
| Den kørende app | API-lister 200, forside, Gives væk, Søges og login 200, Min side uden login 302 |

## Vigtig lærdom (fag 1)
- **Opdatering af den "rigtige" pakke var ikke nok.** Det naturlige gæt var at opdatere EF Core til 10.0.13. AI
  tjekkede nuspec-filen og så, at selv den nyeste `SqlClient` (6.1.7) stadig peger på `Pkcs` 9.0.11. Gættet ville have
  efterladt sårbarheden.
- **Sikkerhed ændrer sig uden kodeændringer.** Det samme projekt var grønt den 30. september og havde en sårbarhed med
  høj alvor den 19. oktober.
- **Midlertidig rettelse:** Den direkte reference skal fjernes igen, når `SqlClient` selv bruger en rettet version.
  Kommentaren i `.csproj` siger det.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.** Alaa bad AI om at vælge den bedste løsning.

| Fund | Beslutning | Begrundelse |
|---|---|---|
| D1 sårbar Pkcs | Rettet | ... |
| D2 patch-opdatering | Rettet | ... |
| D3 løbende tjek | Accepteret som rutine | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
