# Login og de tre valgfag

Oversigt over, hvor featuren Login bruger de tre valgfag. Kravene står i [login.md](login.md), og fundene i
[login-sikkerhed.md](login-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Specifikation først:** `login.md` blev skrevet og godkendt af Alaa, før der blev skrevet kode. Det er en forbedring i forhold
  til Brugeroprettelse.
- **11 krav (L1-L11) med acceptkriterier**, som hver kan afprøves og er koblet til OWASP.
- **Tests fra kravene:** `LockoutSettingsTests` (L3) og `ReturnUrlRulesTests` (L7). Sammen med de gamle er der 46 tests.
- **Afprøvning mod kravene:** Tabellen i `login.md` viser resultatet pr. krav.
- **Lag for lag:** Infrastructure, derefter Web, med test og stop imellem.
- **Ærligt:** L10 (logs) og nulstilling af tælleren (L4) er ikke afprøvet automatisk. Krav L6 (8 timers cookie) er ikke målt.

## Fag 3: Application Security
| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Ens fejlbesked ved forkert e-mail og adgangskode | L2 | A07 |
| Lockout efter 5 forsøg i 15 minutter | L3, L4 | A07 |
| Rate limiting, 10 forsøg i minuttet pr. IP | L5 | A04 |
| Sikker cookie (`HttpOnly`, `Secure`, `SameSite=Lax`, 8 timer) | L6 | A02 / A05 |
| Kun lokale `returnUrl` (og tests) | L7 | A01 |
| Anti-CSRF på login og log ud | L8 | A01 |
| Log ud kræver token og fjerner browserens session | L9 | A07 |
| Neutral logning uden e-mail og adgangskode | L10 | A09 |
| Kun nødvendige felter, ingen ubrugte login-metoder (passkeys, eksterne logins, 2FA fjernet) | L11 | A05 (mindre angrebsflade) |

**Kendte begrænsninger:** Kontolås afslører, at kontoen findes. Stjålet cookie virker efter log ud. Rate limit pr. IP
bag en proxy. Timing kan afsløre kendte e-mails. Se `login-sikkerhed.md` for de fulde fund.

## Fag 1: AI som din digitale sikkerhedspartner
- **Trusselsmodel (STRIDE)** blev lavet før koden (i `login.md`) og pegede på de krav, der forsvarer mod hver trussel.
- **AI fandt et hul i skabelonen før den blev kodet:** `lockoutOnFailure` var `false`, så lockout aldrig virkede.
- **AI-sikkerhedsgennemgang** efter koden fandt 8 punkter, blandt andet en **open redirect (G1) på registreringssiden**,
  som blev bekræftet ved at afprøve den kørende app.
- **AI tog fejl og lærte af det:** Den troede, skabelonens kode beskyttede mod open redirect, fordi en kommentar sagde det.
  Afprøvningen viste det modsatte. Den tidligere gennemgang af Brugeroprettelse missede fejlen, og den er føjet til
  som F10.
- **Menneskelig vurdering (Alaa):** godkendte specifikationen og værdierne, valgte at fjerne "Husk mig", passkeys, 2FA,
  eksterne logins og "Glemt adgangskode", og afprøvede siden i browseren. Valg af hvilke fund der rettes skrives i
  `login-sikkerhed.md`.

## Åbne punkter
1. G1-G3 er rettet og afprøvet igen.
2. G5-G7 til senere eller produktion.
3. Næste feature: Min Side. Start med `docs/min-side.md` (krav og trusselsmodel), og genbrug lærdommen: afprøv mod den kørende app.
