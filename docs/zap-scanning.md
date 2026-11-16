# ZAP-scanning af Web: fund, rettelser og ny scanning

Hører til fag 3 (Application Security) og fag 1 (AI som sikkerhedspartner). Gælder hele Web, ikke én feature.

Alaa scannede Web med OWASP ZAP 2.17.0 (ZAP by Checkmarx) 2026-11-16. Web kørte lokalt i Development på
`https://localhost:7032`, og API'et på `https://localhost:7011`. ZAP kørte i **Safe Mode** med **Manual Explore**:
Alaa klikkede rundt i en browser, der gik gennem ZAP, og ZAP's **passive** scanning så på alle svar. Der blev ikke
kørt nogen aktiv scanning (angreb). Siderne var forsiden, Gives væk, Søges, en annonce, Opret konto (uden at
oprette), Log ind med testkontoen, Min side, Mine opslag og Log ud. Konteksten var `https://localhost:7032.*`, og
begge scanninger dækkede de samme 18 adresser.

AI (Claude Code) læste ZAP-rapporten, holdt hvert fund op mod koden og foreslog rettelser. Alaa besluttede, hvad der
skulle rettes. Fund er markeret som **Bekræftet** (set i koden eller afprøvet) eller **Ikke undersøgt**.

**Afgrænsning:** ZAP ser kun trafikken mellem browseren og Web. Web's kald til API'et sker på serveren med et kort
JWT, så API'et er ikke scannet. Det er afprøvet med Postman og curl i stedet (se feature-dokumenterne).

## Fund i første scanning

0 High, 4 Medium, 4 Low, 4 Informational. De fire CSP-fund er ét problem.

| # | ZAP-fund | Risiko | Vurdering | Status | Beslutning |
|---|---|---|---|---|---|
| Z1 | CSP: Failure to Define Directive with No Fallback, Wildcard Directive, script-src unsafe-inline, style-src unsafe-inline | Medium (4 fund) | Web satte ingen CSP selv. Den eneste header var Blazor's `frame-ancestors 'self'` mod clickjacking, så der var intet ekstra lag mod XSS. Razor koder output som standard, så det er dybdeforsvar, ikke et hul. OWASP A05:2021 | Bekræftet | Rettet |
| Z2 | Cookie Without Secure Flag | Low | Antiforgery-cookien manglede `Secure`. Login-cookien har `SecurePolicy.Always`, men antiforgery brugte standarden. Samme regel, to indgange | Bekræftet | Rettet |
| Z3 | X-Content-Type-Options Header Missing | Low | `nosniff` blev ikke sat nogen steder | Bekræftet | Rettet |
| Z4 | Strict-Transport-Security Header Not Set | Low | `UseHsts()` kører kun uden for Development (`Program.cs`), fordi HSTS på localhost kan låse browseren til HTTPS for alle lokale apps. I drift er HSTS slået til | Bekræftet (koden) | Accepteret: falsk alarm i udvikling |
| Z5 | Big Redirect Detected | Low | `POST /Account/Login` svarer 302 med 8 KB indhold. Sandsynligvis login-sidens HTML, men indholdet er ikke set | Ikke undersøgt | Åben: tjek svaret i ZAP |
| Z6 | Information Disclosure - Suspicious Comments | Info | Kommentar med ordet "user" i Microsofts egen `ReconnectModal.razor.js` | Bekræftet | Falsk alarm |
| Z7 | Re-examine Cache-control Directives | Info | Siderne sender `no-cache, no-store`, så intet caches. ZAP foreslår også `must-revalidate`, som ikke ændrer noget her | Bekræftet | Accepteret |
| Z8 | Authentication Request / Session Management Response Identified | Info | ZAP genkendte login-formularen (med antiforgery-token) og cookies. Ikke sårbarheder | Bekræftet | Kun information |

Fund på `hot-reload-settings.json` og `dotnet-browser-tools` findes kun under udvikling.

## Rettelser (gren `ZCZAP`)

Alle i Web. Ingen ændring af funktionalitet, forretningsregler eller API.

| Fund | Ændring | Fil |
|---|---|---|
| Z2 | `AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always)` | `Program.cs` |
| Z3 | Middleware sætter `X-Content-Type-Options: nosniff` på alle svar, også filer, fejlsider og 429. Ligger efter fejlhåndteringen, så den også gælder, når en fejlside vises | `Program.cs` |
| Z1 | Samme middleware sætter CSP: `default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'self'`. Ingen `unsafe-inline`. `data:` er til Bootstraps ikoner | `Program.cs` |
| Z1 | Blazor's egen CSP-header slået fra (`ContentSecurityFrameAncestorsPolicy = null`), så reglen kun står ét sted. Vores CSP har selv `frame-ancestors 'self'` | `Program.cs` |
| Z1 | `<ImportMap />` fjernet, fordi den er et inline-script. Sidens egne scripts har allerede fingerprintede navne i HTML'en | `Components/App.razor` |
| Z1 | `style="height: 140px"` på beskrivelsen flyttet til klassen `listing-description` | `CreateListing.razor`, `wwwroot/app.css` |

**Grænse aftalt på forhånd:** hvis CSP'en havde krævet `unsafe-inline` for scripts, ville den være dokumenteret som
kendt begrænsning i stedet, fordi den så næsten ingen beskyttelse giver. Det blev ikke nødvendigt.

**Kendt bivirkning:** Visual Studios hot reload (automatisk genindlæsning) virker ikke længere, fordi CSP'en ikke
tillader dens websocket på en anden port. Appen virker som før. Bevidst valg: samme CSP under udvikling og i drift.

## Afprøvning efter rettelserne

| Afprøvning | Resultat |
|---|---|
| Build og tests | 0 fejl, 249 tests bestået |
| `curl`/`Invoke-WebRequest` mod `/`, `/gives-vaek`, `/Account/Login`, en ukendt side (404) og `app.css` | Én CSP-header og `nosniff` på alle |
| Antiforgery-cookie | `secure; samesite=strict; httponly` |
| Inline-scripts og style-attributter i login-siden | 0 og 0 |
| Alaa i browser med udviklerværktøjer: forside, Gives væk, Søges, annonce, log ind, Opret annonce (kun siden), Min side, log ud, menuen og "vis adgangskode" | Virkede som før. Beskrivelsesfeltet har samme højde. Ingen CSP-fejl i konsollen |
| Alaa på `/counter` (eneste side med live-forbindelse) | Websocket forbundet, tælleren virkede. Reconnect-dialogen kom frem, da Web blev stoppet. Ingen CSP-fejl |

## Ny scanning (samme fremgangsmåde)

| | Før | Efter |
|---|---|---|
| High | 0 | 0 |
| Medium | 4 (Z1) | **0** |
| Low | 4 (Z2, Z3, Z4, Z5) | 2 (Z4, Z5) |
| Informational | 4 | 4 (Z6, Z7, Z8) |

Z1, Z2 og Z3 er væk. Tilbage er Z4 (falsk alarm i udvikling), Z5 (ikke undersøgt) og de fire informationsfund.
Rapporterne ligger uden for repo'et (`Rapport/Zap-baseline.html` og `Rapport/Zap-efter.html`), fordi de indeholder
testkontoens e-mail og hele trafikken.

## Vigtig lærdom (fag 1)

- **Et værktøj udefra finder noget andet end kodegennemgang.** Ingen af de tidligere AI-gennemgange så på
  sikkerheds-headers, fordi de fulgte en features krav. ZAP så på alle svar på tværs af features.
- **Fire fund kan være ét problem.** ZAP's fire CSP-fund havde én årsag: der var ingen CSP. Antallet af fund siger
  ikke noget om antallet af problemer.
- **Samme regel, to indgange igen:** login-cookien var `Secure`, antiforgery-cookien var ikke.
- **En rettelse kan have følger andre steder:** CSP'en krævede ændringer i `App.razor` og `CreateListing.razor` og
  slog hot reload fra. Derfor blev den afprøvet i browseren med konsollen åben, også live-forbindelsen.

## Menneskelig vurdering

**UDKAST, ret til så det er dine egne ord.** Alaa valgte at rette Z1-Z3 efter AI'ens anbefaling.

| Fund | Beslutning | Begrundelse |
|---|---|---|
| Z1 CSP | Rettet | ... |
| Z2 Secure-cookie | Rettet | ... |
| Z3 nosniff | Rettet | ... |
| Z4 HSTS | Accepteret | ... |
| Z5 Big Redirect | Åben | ... |

### Min vurdering af AI'ens rolle (skriv selv)
- **Det AI hjalp mig med:** ...
- **Det jeg ikke stolede på, og hvorfor:** ...
- **Det jeg selv tjekkede eller afprøvede:** ...
