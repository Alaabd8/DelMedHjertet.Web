# Opret annonce: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[opret-annonce.md](opret-annonce.md).

**Vigtigt forbehold for denne gennemgang:** Den er lavet ved at læse koden (`ListingsController`, `Program.cs` i API
og Web, `ApiTokenSettings`, `ApiTokenIssuer`, `ListingApiClient`, `CreateListingCommandHandler`, `Listing`,
`ListingConfiguration`, `CreateListing.razor`). Jeg kunne ikke selv køre appen eller testene, fordi min adgang til
terminalen var midlertidigt utilgængelig. Det er præcis den fejl, vi lærte af ved Login (G1): en gennemgang af kode
alene er ikke nok. `opret-annonce.md` (afsnit "Rækkefølge") viser, at API-laget allerede er afprøvet mod den kørende
app 2026-09-28 (uden token, falsk nøgle, `alg: none`, forkert udsteder/modtager, udløbet token → alle 401). De
afprøvninger tæller med og er ikke gentaget her.

**Opdatering (Alaa, samme dag):** `dotnet build` og `dotnet test` kørt lokalt: build succeeded, **89/89 tests
bestået** (0 fejl). A1 og A14 er afprøvet af Alaa i browseren.

**Opdatering (AI, samme dag, terminalen virkede igen):** A9, A10 og V6 er afprøvet mod den kørende app med to nye
testbrugere, som blev slettet bagefter. Se tabellen "Efterprøvning". Alle punkter er nu afprøvet.

## Fund (fra kodelæsning)

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| V1 | Info | **Godt:** Signeringsalgoritmen er låst til `HmacSha256` i `TokenValidationParameters.ValidAlgorithms`. Det forhindrer både `alg: none` og RS256/HS256-forveksling (en kendt JWT-svaghed). Bekræftet ved kodelæsning og allerede afprøvet i praksis (se ovenfor). | Bekræftet | Ingen handling |
| V2 | Info | **Godt:** `CreateListingCommand` har kun de fire felter, brugeren må sætte (A8). Ejer, status og tidspunkt findes slet ikke på kommandoen, så de kan ikke sendes med, uanset hvad en klient forsøger (fx med Postman). | Bekræftet | Ingen handling |
| V3 | Info | **Godt:** Kategorien er en `enum`, der starter ved 1, så værdien 0 (ikke sat) aldrig er gyldig. En ukendt værdi (fx 99 fra Postman) fanges to gange: i `CreateListingCommandHandler.Validate` og igen i `Listing`s konstruktør (A5, A12, dybdeforsvar). Bekræftet af `ListingTests.RejectsUnknownCategory` og `CreateListingTests`. | Bekræftet | Ingen handling |
| V4 | Info | **Godt:** Sletning af en profil sletter nu også brugerens annoncer via `OnDelete(DeleteBehavior.Cascade)` i `ListingConfiguration`, med en kommentar om retten til at blive glemt. Uden det ville sletning af en konto enten fejle (fremmednøgle-konflikt) eller efterlade "forældreløse" annoncer. | Bekræftet | Ingen handling |
| V5 | Lav | Titel og beskrivelse gemmes og vises i dag kun på bekræftelsessiden, hvor Razor koder dem automatisk som tekst (A11, bekræftet af `ScriptTextIsKeptAsPlainText`-testen og koden i `CreateListing.razor`). Når den kommende feature "Gives væk" skal vise andre brugeres annoncer, skal den samme regel huskes der: aldrig `MarkupString` på brugerens tekst. | Sandsynligt (fremadrettet risiko, ikke en fejl nu) | Noter til næste feature |
| V6 | Lav | Rate limiting for annoncer er defineret som `10 i timen pr. bruger`, men det er ikke afprøvet, at grænsen faktisk rammes fra selve Web-siden (kun API-lagets 401-scenarier er afprøvet ifølge `opret-annonce.md`). Uden test kan man ikke være sikker på, at partition-nøglen (brugerens `sub`-claim) er tilgængelig på det tidspunkt, rate limiteren kører. | **Afprøvet: OK** | Bruger A fik 10 oprettet og 429-beskeden ved nr. 11. Bruger B kunne stadig oprette bagefter, så grænsen er pr. bruger |
| V7 | Lav | Samme kendte begrænsninger som ved Login gælder her: et token, der på en eller anden måde lækkede fra Web-serveren, ville virke i op til 5 minutter uden yderligere tjek (ingen jti/engangsbrug). Risikoen er lille, fordi tokenet aldrig sendes til browseren, og er allerede skrevet ned i `opret-annonce.md`. | Bekræftet, kendt | Ingen ny handling |

**Ikke fundet ved kodelæsning:** SQL injection (EF Core), mass assignment (A8), algoritme-forveksling i JWT (A15),
manglende input-validering (A3-A6, dobbelt tjekket i Domain og Application), øjeblikkelig XSS på bekræftelsessiden.

## Efterprøvning mod den kørende app

| Krav | Hvad der skal afprøves |
|---|---|
| A9 | **Bekræftet** (AI): formularen sendt uden antiforgery-token gav 400, og intet blev oprettet |
| A10 | **Bekræftet** (AI): 11 oprettelser i træk som samme bruger. Nr. 1-10 blev oprettet, nr. 11 viste "Du har oprettet mange annoncer på kort tid. Prøv igen om en time." |
| A14 | ~~Se selve siden i browseren: kun Titel, Beskrivelse, Kategori og By, med danske fejlbeskeder~~ **Bekræftet** (Alaa, skærmbillede): korrekte felter, danske fejlbeskeder ved tomme felter |
| A1 | ~~Gå til `/annoncer/opret` uden at være logget ind, og se, at man sendes til login og tilbage igen~~ **Bekræftet** (Alaa): blev sendt til login og landede tilbage på `/annoncer/opret` |
| V6 | **Bekræftet** (AI): bruger B kunne oprette, efter bruger A havde ramt grænsen |
| V4 | **Bekræftet** (AI): da testbrugerne blev slettet, forsvandt deres 11 testannoncer også (cascade) |

## Vigtig lærdom (fag 1), videreført fra Login
Denne feature er bygget, efter vi lærte af open redirect-fejlen i Login (G1): fund skal bekræftes mod den kørende
app, ikke kun ved at læse koden eller stole på kommentarer. API-laget blev da også afprøvet løbende under
udviklingen (se `opret-annonce.md`, trin 5). Denne gennemgang kunne af tekniske grunde ikke selv køre appen, og det
står tydeligt ovenfor, så ingen forveksler kodelæsning med afprøvning.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.**

| Fund | Beslutning | Begrundelse |
|---|---|---|
| V5 (fremadrettet XSS-risiko) | ... | ... |
| V6 (rate limit) | Afprøvet, virker | ... |
| V7 (kendt, accepteret) | Accepteret (som ved Login) | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg selv tjekkede eller afprøvede (fx manuel test af API'et 2026-09-28):** ...
- **Det jeg stadig mangler at afprøve:** ...
