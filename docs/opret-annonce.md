# Opret annonce: specifikation

**Status:** GODKENDT af Alaa (2026-09-28). Bygges lag for lag.

Hører til de tre valgfag: fag 2 (specifikation først), fag 3 (sikkerhedskrav mod OWASP) og fag 1 (AI-trusselsmodel og
-gennemgang). Oversigt pr. fag udfyldes til sidst i `opret-annonce-valgfag.md`.

## Formål
En bruger, der er logget ind, kan oprette en annonce for en ting, der gives gratis væk, så andre senere kan finde den.

## Afgrænsning
**Med:** formular på `/annoncer/opret` med titel, beskrivelse, kategori og by. Web sender annoncen til API'et, som
gemmer den med ejer, status "Aktiv" og oprettelsestidspunkt. Brugeren ser en bekræftelse bagefter.

**Ikke med (bevidst):** billeder, redigering, sletning, visning af én annonce, liste/søgning ("Gives væk"),
efterlysninger ("Søges") og reservation. De kommer som egne features bagefter. Billeder er udeladt, fordi upload er en
selvstændig sikkerhedsrisiko (filtype, størrelse, lagring), som bør have sin egen spec.

## Løsning i lagene
Flow: Blazor-formular → `ListingApiClient` (Web) → `POST /api/listings` (API) → `CreateListingCommandHandler`
(Application) → `Listing` (Domain) → `ListingRepository` (Infrastructure) → database.

| Lag | Ansvar |
| --- | --- |
| Domain | Ny entitet `Listing : EntityBase` med `OwnerId` (User.Id), titel, beskrivelse, kategori, by, status og oprettelsestid. Beskytter reglerne i A3-A7, så en annonce aldrig kan blive ugyldig. |
| Application | `CreateListingCommand` (kun de felter brugeren må sætte) og `CreateListingCommandHandler`. Kontrakt `IListingRepository`. Finder ejerens `User` ud fra Identity-ID'et. |
| Infrastructure | EF Core-konfiguration, migration (tabel `Listings` med fremmednøgle til `UserProfiles`), `ListingRepository`, DI. |
| API | `ListingsController` med `[Authorize]`. Validerer adgangstokenet, læser ejerens ID fra tokenet, rate limiting pr. bruger, status 201/400/401/429. |
| Web | Dansk formular med `[Authorize]` og antiforgery. `ListingApiClient` laver et kortlivet adgangstoken for den bruger, der er logget ind, og sender det med til API'et. |

### Hvorfor API'et skal vide, hvem brugeren er
Brugeroprettelse gik gennem API'et uden login, fordi brugeren ikke fandtes endnu. At oprette en annonce kræver derimod,
at API'et ved, hvem brugeren er. Login-cookien ligger i Web og når aldrig frem til API'et.

**Løsning: kortlivet adgangstoken (JWT) fra Web til API.**
1. Brugeren logger ind i Web som i dag (cookie). Login ændres ikke.
2. Når der oprettes en annonce, laver Web et token med brugerens Identity-ID (`sub`), udsteder (`iss`),
   modtager (`aud`) og en levetid på 5 minutter. Tokenet signeres med en hemmelig nøgle.
3. Web sender tokenet i headeren `Authorization: Bearer ...` fra Web-serveren til API'et. Tokenet kommer aldrig ud i
   browseren.
4. API'et tjekker signatur, udsteder, modtager og udløb. Ejeren læses kun fra tokenet.

**Fravalgt:** at Web sender bruger-ID'et i selve forespørgslen. Så kunne alle, der kan kalde API'et, oprette annoncer i
en anden brugers navn (bryder A2).

## Krav og acceptkriterier

| ID | Krav | Acceptkriterium (kan afprøves) | OWASP |
|---|---|---|---|
| A1 | Kun brugere, der er logget ind, kan oprette | `/annoncer/opret` uden login sender til login-siden og tilbage igen bagefter | A01 |
| A2 | Ejeren kommer fra login, aldrig fra input | Annoncen gemmes altid med brugeren fra tokenet. Der findes intet felt i forespørgslen, der kan ændre det | A01 |
| A3 | Titel | Trimmes og skal være 3-100 tegn | A03 / A04 |
| A4 | Beskrivelse (frivillig) | Må være tom. Trimmes og må højst være 2000 tegn. Tom gemmes som tom tekst, ikke `null` | A03 / A04 |
| A5 | Kategori | Skal være én af Mad, Tøj, Møbler, Elektronik, Andet. En ukendt værdi (fx sendt med Postman) afvises | A03 / A04 |
| A6 | By | Trimmes og skal være 2-60 tegn | A03 / A04 |
| A7 | Status og tid sættes af systemet | En ny annonce er altid "Aktiv", og oprettelsestiden er serverens UTC-tid | A01 |
| A8 | Kun tilladte felter bindes (ingen mass assignment) | Kommandoen har kun titel, beskrivelse, kategori og by. Id, ejer, status og tid ignoreres, hvis de sendes med | A01 |
| A9 | Anti-CSRF på formularen | Formularen afvises uden gyldigt antiforgery-token | A01 |
| A10 | Rate limiting mod spam | Mere end 10 oprettelser i timen fra samme bruger afvises i API'et med 429 og en dansk besked i Web | A04 |
| A11 | Sikker visning af brugerens tekst | Tekst som `<script>alert(1)</script>` gemmes som tekst og vises aldrig som HTML (ingen `MarkupString`) | A03 |
| A12 | Validering sker på serveren | Domain og Application validerer altid, også når API'et kaldes direkte | A04 |
| A13 | Ingen følsomme data i logs | Loggen indeholder kun annonce-ID og bruger-ID, ikke tekst, e-mail, navn eller token | A09 |
| A14 | Dansk og enkel side | Felterne Titel, Beskrivelse, Kategori (dropdown) og By, knappen "Opret annonce" og danske fejlbeskeder ved hvert felt | Brugbarhed |
| A15 | API'et kræver et gyldigt token | Kald uden token, med forkert signatur, forkert udsteder/modtager eller udløbet token giver 401, og intet gemmes | A01 / A07 |
| A16 | Tokenet er kortlivet og holdes på serveren | Levetid 5 minutter. Tokenet laves og bruges kun i Web-serveren og sendes aldrig til browseren | A02 / A07 |
| A17 | Signeringsnøglen er hemmelig | Nøglen er mindst 32 byte, ligger i user secrets (lokalt) og aldrig i git eller appsettings. Mangler den, starter appen ikke | A02 / A05 |

**Værdier:** Længderne i A3 og A6, højst 2000 tegn i A4 og grænsen på 10 i timen i A10 er godkendt af Alaa. 5 minutters levetid i A16 er
mit forslag.

## Trusselsmodel (STRIDE)

| Trussel | Eksempel | Forsvar (krav) |
|---|---|---|
| **S**poofing | Oprette en annonce i en anden brugers navn ved at sende et andet ejer-ID, eller lave et falsk token | A1, A2, A8, A15, A17 |
| **T**ampering | Sende status "Reserveret", en falsk dato eller en ukendt kategori med Postman. Ændre `sub` i et token | A5, A7, A8, A12, A15 (signatur) |
| **R**epudiation | En bruger nægter at have oprettet en annonce | Ejer og oprettelsestid gemmes. Neutral log med annonce-ID og bruger-ID (A13) |
| **I**nformation disclosure | Personlige data eller token i logs og fejlbeskeder. Nøglen lækker via git | A13, A17, generelle fejlbeskeder |
| **D**enial of service | Oprette tusindvis af annoncer eller sende meget lange tekster | A3, A4, A6 (længdegrænser), A10, begrænset request-størrelse |
| **E**levation of privilege | Script i beskrivelsen, der kører i andre brugeres browser (stored XSS). CSRF, der opretter annoncer i offerets navn. Genbrug af et stjålet token | A9, A11, A16 |

**Kendte begrænsninger (forslag):**
- Der er ingen moderation. Upassende indhold kan oprettes. Det er uden for MVP.
- Et stjålet token kan bruges, til det udløber (højst 5 minutter). Det tjekkes ikke mod sikkerhedsstemplet. Risikoen er
  lille, fordi tokenet aldrig forlader Web-serveren.
- Web og API deler én signeringsnøgle (symmetrisk, HMAC). Kender man nøglen, kan man lave tokens. I drift bør den ligge i
  en nøgleboks (fx Azure Key Vault), eller man kan skifte til asymmetriske nøgler.
- Rate limiting er pr. bruger i én API-proces. Ved flere servere skal grænsen deles.
- A11 kan først afprøves helt, når annoncer vises (næste feature). I denne feature kontrolleres det på bekræftelsessiden.

## Adresser (nu og fremover)

| Side / endpoint | Adresse | Hvornår |
|---|---|---|
| Opret annonce | `/annoncer/opret` | Denne feature |
| Opret-endpoint | `POST /api/listings` | Denne feature |
| Se én annonce | `/annoncer/{id}` og `GET /api/listings/{id}` | Næste feature |
| Liste over ting, der gives væk | `/gives-vaek` (findes allerede) | Senere |
| Redigér annonce | `/annoncer/{id}/rediger` | Senere |

Linket "Opret opslag" i menuen ændres til `/annoncer/opret`, og `/opret-opslag` fjernes fra "Kommer snart"-siden.

## Test og kontrol
- **Automatisk (forretningslogik, jf. aftalen):**
  - Domain: `Listing` afviser for kort og for lang titel og by, for lang beskrivelse (tom er tilladt), trimmer tekst, afviser ukendt kategori,
    og en ny annonce er altid "Aktiv" med ejer sat.
  - Application: handleren validerer før noget gemmes, bruger ejeren fra argumentet (ikke fra kommandoen) og afviser,
    hvis brugeren ikke har en profil. Testes med fakes.
  - Token-indstillingerne (levetid, udsteder, modtager, krav om nøglelængde), på samme måde som `LockoutSettingsTests`.
- **Manuelt mod den kørende app:** A1, A2, A8, A9, A10, A11, A13, A14, A15 (med Postman eller `curl`: uden token,
  falsk token, udløbet token).
- Til sidst AI-sikkerhedsgennemgang (`opret-annonce-sikkerhed.md`), afprøvet mod appen og ikke kun ved at læse koden
  (lærdommen fra login).

## Rækkefølge (ét lag ad gangen)
1. Godkend denne specifikation.
2. Domain: `Listing`, `ListingCategory`, `ListingStatus`, med tests. (Færdig, se `ListingTests`)
3. Application: kommando, handler og `IListingRepository`, med tests. (Færdig, se `CreateListingTests`)
4. Infrastructure: EF-konfiguration, migration og repository. (Færdig: `ListingConfiguration`, `ListingRepository`,
   migration `AddListings`, `AddListingInfrastructure`. Ingen automatiske tests, jf. aftalen om kun forretningslogik)
5. API: token-validering, `ListingsController`, rate limiting. (Færdig. `ApiTokenSettingsTests`. Afprøvet mod det
   kørende API 2026-09-28: uden token, falsk nøgle, `alg: none`, forkert udsteder, forkert modtager og udløbet token gav
   alle 401. Gyldigt token for en ukendt bruger gav 400 "Din profil blev ikke fundet". Uden nøgle i user secrets
   starter API'et ikke (A17). Rate limiting afprøves, når Web-laget er klar)
6. Web: token-udstedelse, `ListingApiClient`, formular, bekræftelse og nyt menulink. (Færdig: `ApiTokenIssuer`,
   `ListingApiClient`, `ListingCategoryText`, `CreateListing.razor`. Afprøvet: `/annoncer/opret` uden login giver 302 til
   `/Account/Login?ReturnUrl=%2Fannoncer%2Fopret` (A1), og `/opret-opslag` giver 404)
7. Manuel afprøvning mod kravene og AI-sikkerhedsgennemgang. Fund noteres.
8. Oversigt pr. fag i `opret-annonce-valgfag.md`.

Efter hvert lag stopper jeg, forklarer koden og kører testene, indtil du siger "næste lag".

## Beslutninger (Alaa, 2026-09-25)
1. **Web går gennem API'et**, så vi holder Onion-kursen med API'et som adgangen til Application. Brugeren
   identificeres med et kortlivet token fra Web til API (se ovenfor).
2. Kun "gives væk". Billeder venter.
3. Værdierne i A3-A6 og A10 er godkendt.
4. Adresserne følger tabellen ovenfor (`/annoncer/opret`).
5. (2026-09-28) Beskrivelse er frivillig, 0-2000 tegn (A4).
6. (2026-09-28) `IListingRepository` har GetById, Add, Update og Delete ligesom `IUserRepository`, så de to repositories
   er ens. Repository'et tjekker ikke ejerskab. Det gør handlerne for Redigér og Slet, når de bygges (A01).
