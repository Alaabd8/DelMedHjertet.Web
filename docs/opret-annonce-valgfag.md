# Opret annonce og de tre valgfag

Oversigt over, hvor featuren Opret annonce bruger de tre valgfag. Kravene står i [opret-annonce.md](opret-annonce.md),
fundene i [opret-annonce-sikkerhed.md](opret-annonce-sikkerhed.md).

## Fag 2: AI Specification Driven Development
- **Specifikation og trusselsmodel først:** `opret-annonce.md` blev skrevet og godkendt, før koden blev bygget, med 17 krav
  (A1-A17), acceptkriterier og en STRIDE-tabel. Beslutninger undervejs (fx at beskrivelsen er frivillig, og at
  `IListingRepository` har de samme fire metoder som `IUserRepository`) er skrevet ned med dato, så de kan spores.
- **Genbrugt mønster:** Repository-grænsefladen følger samme form som Brugeroprettelse (GetById, Add, Update, Delete),
  bevidst valgt for at holde koden ens på tværs af features (høj kohæsion, ens kobling), selv hvor kun `Add` bruges
  lige nu (se [[feedback-cohesion-coupling-solid]]).
- **Tests skrevet ud fra kravene:** 15 Domain-tests (`ListingTests`), 9 Application-tests (`CreateListingTests`) og
  6 tests af token-indstillingerne (`ApiTokenSettingsTests`), alle med fakes, ingen database eller UI i testene.
- **Lag for lag:** Domain → Application → Infrastructure → API → Web, med et bygge-trin markeret "Færdig" i
  specifikationen for hvert lag.
- **Ærligt:** Denne sikkerhedsgennemgang blev lavet uden at kunne køre appen (se forbeholdet i
  `opret-annonce-sikkerhed.md`). A9, A10 og A14 mangler stadig en afprøvning mod den kørende app.

## Fag 3: Application Security
| Kontrol | Krav | OWASP Top 10 (2021) |
|---|---|---|
| Kun login kan oprette, ejer læses kun fra tokenet | A1, A2 | A01 |
| Kun tilladte felter kan bindes (ingen mass assignment) | A8 | A01 |
| Titel, beskrivelse, kategori og by valideres i både Domain og Application | A3-A6, A12 | A03 / A04 |
| Status og oprettelsestid sættes altid af systemet | A7 | A01 |
| Anti-CSRF på formularen | A9 | A01 |
| Rate limiting, 10 annoncer i timen pr. bruger | A10 | A04 |
| Ingen HTML fra brugerens tekst vises som markup | A11 | A03 |
| Neutral logning (kun annonce-ID og bruger-ID) | A13 | A09 |
| Kortlivet, signeret adgangstoken (JWT) fra Web til API, kun 5 minutter, forlader aldrig Web-serveren | A15, A16 | A01 / A02 / A07 |
| Signeringsnøglen er mindst 32 byte, ligger i user secrets, og appen starter ikke uden den | A17 | A02 / A05 |
| Sletning af en profil sletter også brugerens annoncer (cascade) | Ikke et nummereret krav, men en bevidst GDPR-beslutning | - |

**Kendte begrænsninger** (fra `opret-annonce.md` og gennemgangen): ingen moderation af indhold, et lækket token
kan bruges op til 5 minutter, symmetrisk nøgle delt mellem Web og API, rate limit er pr. proces (ikke delt ved flere
servere), og reglen om ikke at vise brugerens tekst som HTML skal huskes igen, når annoncer skal *vises* i en senere
feature.

## Fag 1: AI som din digitale sikkerhedspartner
- **Trusselsmodel (STRIDE) før koden:** lavet i `opret-annonce.md`, med hver trussel koblet til de krav, der forsvarer
  mod den.
- **Lærdommen fra Login blev genbrugt direkte:** Fordi AI tidligere (Login, fund G1) fejlagtigt stolede på en
  kommentar i stedet for at afprøve koden, blev API-laget denne gang afprøvet løbende mod den kørende app allerede
  under udviklingen (se trin 5 i `opret-annonce.md`): uden token, falsk nøgle, `alg: none`, forkert udsteder/modtager
  og udløbet token gav alle 401, før Web-laget overhovedet var bygget.
- **Denne sikkerhedsgennemgang var kun kodelæsning**, fordi terminaladgangen var midlertidigt nede. Det står tydeligt i
  `opret-annonce-sikkerhed.md`, i stedet for at fremstå som en fuld afprøvning. Det er selv et eksempel på at være
  ærlig om AI'ens begrænsninger i øjeblikket, fremfor at foregive mere sikkerhed end der er belæg for.
- **Menneskelig vurdering (Alaa):** godkendte specifikationen, værdierne (A3-A6, A10) og beslutningen om, at
  repositoryet skal ligne `IUserRepository`. Din vurdering af sikkerhedsfundene skrives i
  `opret-annonce-sikkerhed.md`.

## Åbne punkter
1. Afprøv A1, A9, A10, A14 mod den kørende app (tabellen "Anbefalet efterprøvning" i sikkerhedsdokumentet).
2. Udfyld "Menneskelig vurdering" i `opret-annonce-sikkerhed.md`.
3. Byg og kør hele testsuiten igen for at bekræfte, at alt stadig er grønt (blev ikke kørt i denne gennemgang).
4. Næste feature: at *vise* annoncer ("Gives væk"). Husk V5 (aldrig `MarkupString` på brugerens tekst) fra starten.
