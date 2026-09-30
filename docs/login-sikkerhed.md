# Login: AI-sikkerhedsgennemgang

Hører til fag 1 (AI som sikkerhedspartner) og fag 3 (Application Security). Kravene og trusselsmodellen står i
[login.md](login.md).

Gennemgangen er lavet af AI (Claude Code) ved at læse `Login.razor`, `Program.cs` (Web), `DependencyInjection.cs`,
`ReturnUrlRules`, log ud-endpointet og `Register.razor`. Fund er markeret som **Bekræftet** (set i koden eller
afprøvet mod den kørende app) eller **Sandsynligt** (ikke afprøvet).

## Fund

| # | Alvor | Fund | Status | Beslutning |
|---|---|---|---|---|
| G1 | **Høj** | **Open redirect på registreringssiden.** `Register.razor` sender brugeren til `ReturnUrl` uden vores regel. Afprøvet: `/Account/Register?ReturnUrl=//evil.com` gav omdirigering til `https://evil.com/` (302), og `?ReturnUrl=https://evil.com` gav en 500-fejl. Login-siden linker videre med `ReturnUrl`, så et phishing-link kunne føre en ny bruger til et falsk website (A01). | Bekræftet (afprøvet) | **Rettet**: `ReturnUrlRules` bruges i `Register.razor`. Afprøvet igen: `//evil.com` og `https://evil.com` ender på forsiden |
| G2 | Lav-middel | Login-feltet for adgangskode har ingen længdegrænse. En meget lang adgangskode giver dyr hashing (A04). Rate limit (10 i minuttet) og Kestrels grænse for request-størrelse dæmper det. Registrering har en grænse på 128 tegn. | Sandsynligt | **Rettet**: grænse på 128 tegn. Afprøvet med 5000 tegn: samme fejlbesked, ingen hashing |
| G3 | Lav | Log ud sender `returnUrl` fra formularen direkte til `LocalRedirect`. En ugyldig værdi giver en 500-fejl. Ikke udnytteligt, fordi formularen kræver antiforgery-token, men unødvendigt (A05). | Bekræftet (koden) | **Rettet**: log ud sender altid til forsiden. Afprøvet med `returnUrl=https://evil.com` |
| G4 | Middel | Lockout kan misbruges til at låse andres konti ved at gætte forkert 5 gange (DoS). Tidsbegrænset lås (15 min) og rate limit dæmper det. | Bekræftet, kendt risiko | Accepteret |
| G5 | Lav-middel | Log ud sletter kun cookien i browseren. En stjålet cookie virker, til den udløber (8 timer), fordi der ikke er en server-session (L9). | Bekræftet, kendt | **Rettet**: log ud opdaterer nu brugerens sikkerhedsstempel (`UpdateSecurityStampAsync`). En stjålet cookie er ugyldig senest ved næste stempel-tjek (`SecurityStampValidator`, hvert 30. minut) i stedet for at være gyldig resten af de 8 timer |
| G6 | Lav | Login afslører timing-forskel mellem ukendt e-mail (hurtigt svar) og kendt e-mail (hashing). Samme som F3 ved oprettelse. | Sandsynligt, ikke målt | Senere |
| G7 | Lav | Rate limiting bruger IP-adressen. Bag en proxy deler alle samme grænse, og 429-svaret er ren tekst. | Bekræftet, kendt | Til produktion |
| G8 | Info | Godt: samme fejlbesked (L2), lockout (L3), sikker cookie (L6), anti-CSRF (L8), log ud kræver token og ugyldiggør browserens session (L9), ingen e-mail eller adgangskode i login-logs (L10), `returnUrl` på login-siden er sikker (L7, 13 tests). | Bekræftet | Ingen handling |

**Opdatering (Min side, 2026-09-30):** Intervallet for sikkerhedsstemplet er sat ned fra 30 til 5 minutter (fund P2 i
`min-side-sikkerhed.md`). En stjålet cookie holder derfor nu højst 5 minutter efter log ud eller skift af adgangskode.
Afprøvet med to browsere.

## Vigtig lærdom (fag 1)
- **AI'en tog fejl tidligere.** Jeg (AI) sagde, at skabelonens `IdentityRedirectManager` forhindrer open redirects, fordi der står en
  kommentar om det i koden. Jeg tjekkede ikke påstanden. Først da jeg afprøvede den rigtige app, viste den sig at være
  forkert for stier som `//evil.com`.
- **Brugeroprettelse-gennemgangen (F1-F9) fandt ikke G1**, selvom fejlen ligger i `Register.razor`, som jeg læste.
  Fundet er derfor også tilføjet som F10 i `brugeroprettelse-sikkerhed.md`.
- **Konklusion:** En AI-gennemgang af kode er ikke nok. Afprøv mod den kørende app, og læs ikke kommentarer som beviser.

## Forslag til rettelser (kræver Alaas beslutning)

| Fund | Forslag | Størrelse |
|---|---|---|
| G1 | Brug `ReturnUrlRules.LocalOrHome` i `Register.razor` (omdirigering og bekræftelseslink), og tilføj en test | Lille |
| G2 | Tilføj `[StringLength(128)]` på login-adgangskoden | Lille |
| G3 | Log ud sender altid til forsiden og ignorerer `returnUrl` | Lille |
| G5 | Opdatér sikkerhedsstemplet ved log ud (`UpdateSecurityStampAsync`) | Lille |
| G6, G7 | Dokumentér som kendte begrænsninger, eller løs dem senere | Senere |

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.** Alaa har godkendt rettelserne til G1-G3. De øvrige valg er forslag.

| Fund | Beslutning | Begrundelse |
|---|---|---|
| G1 open redirect | Rettet | Høj alvor og en lille rettelse. Afprøvet igen mod den kørende app |
| G2 ingen længdegrænse | Rettet | Billig rettelse, samme grænse (128 tegn) som ved oprettelse |
| G3 log ud | Rettet | Unødvendig fejl og nem at fjerne |
| G4 lockout kan misbruges | Accepteret | Låsen er tidsbegrænset (15 min), og rate limit dæmper misbrug. Beskyttelse mod gætning vægter mere end risikoen for at blive låst |
| G5 stjålet cookie efter log ud | Rettet | Sikkerhedsstemplet opdateres ved log ud. En stjålet cookie holder senest 30 minutter (`ValidationInterval`) i stedet for op til 8 timer. Fuld, øjeblikkelig ugyldiggørelse kræver en server-session — bevidst fravalgt, samme beslutning som før |
| G6 timing | Senere | Ikke målt, og svær at fjerne helt i Identity |
| G7 IP bag proxy og 429-tekst | Til produktion | Kun relevant, når appen ligger bag en proxy |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ... (fx at AI tog fejl om skabelonens beskyttelse mod open redirect)
- **Det jeg selv tjekkede eller afprøvede:** ...
