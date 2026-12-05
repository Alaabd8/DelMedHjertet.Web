# Arkitektur

## Projektreferencer

Diagrammets pile viser direkte projektreferencer i csproj-filerne, ikke HTTP-kald. Testprojektet er udeladt for læsbarhed.

```mermaid
flowchart TD
    Web --> Application
    Web --> Infrastructure
    Web --> Domain
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

Domain har ingen projektreferencer. Application refererer kun til Domain. De ydre lag sammensætter og kalder de indre lag. Webs HTTP-kommunikation med API er en runtime-relation og er derfor ikke tegnet som en projektreference.

## Ansvar

Domain beskytter entiteternes lokale regler. Application koordinerer use cases og definerer kontrakter til lagring. Infrastructure implementerer kontrakterne med blandt andet EF Core og Identity. API oversætter HTTP og resultater. Web præsenterer funktionerne i Blazor.

## SOLID og afvejninger

- **SRP:** Reservation, ReserveListingCommandHandler og ReservationRepository har forskellige ansvarsområder: regler, koordinering og lagring.
- **DIP:** Handleren bruger repositoryinterfaces og behøver ikke kende EF Core eller SQL Servers fejlkoder.
- **ISP:** Kontrakter bør afgrænses efter klienternes behov frem for at samle al dataadgang i ét stort interface.
- **OCP og LSP:** Interfaces giver mulighed for alternative implementationer, men disse skal bevare kontrakternes resultater og fejlsemantik. Et interface alene beviser ikke overholdelse.

Høj samhørighed betyder, at sammenhørende regler samles. Lav kobling betyder, at ændringer i fx databaseadgang begrænser deres påvirkning af use cases. Det betyder ikke, at der ingen afhængigheder er.

Dependency injection er sammensætningen af de konkrete implementationer. Registrering af handlere i Infrastructure er ikke i sig selv et SOLID-brud; separate registreringsmetoder kan gøre ansvaret tydeligere. Forretningsregler bør ikke flyttes til brugergrænsefladen alene for at gøre denne enklere.

## Sikkerhed og data

Autentifikation identificerer brugeren; autorisation afgør tilladte handlinger. Domæneregler og databasebegrænsninger beskytter forskellige forhold. Et filtreret unikt indeks sikrer reservationens unikhed, mens Status som concurrency token beskytter mod konkurrerende opdateringer. Se [reservationsforløbet](diagrammer/reservationsforloeb.md).
