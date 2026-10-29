# Dokumentationsoversigt

## Læserækkefølge

1. [Analyse](analyse.md): formål, aktører, krav og risici.
2. [Arkitektur](arkitektur.md): ansvar, projektreferencer og SOLID.
3. [Domænemodel](diagrammer/domaenemodel.md): begreber og relationer.
4. [Klassediagram](diagrammer/klassediagram.md): udvalgte klasser fra implementeringen.
5. [Reservationsforløb](diagrammer/reservationsforloeb.md): samarbejde mellem lagene.
6. [CI og test](ci-og-test.md): eksisterende GitHub Actions og testbeviser.
7. [NuGet-opdateringer](nuget-opdateringer.md): vedligeholdelse og krav før merge.
8. [AI og refleksion](ai-og-refleksion.md): dokumentation af egne valg.

## Specifikationer pr. funktion

De eksisterende dokumenter bevares på deres nuværende placering, så links og kravnumre fortsat virker.

| Specifikation | Sikkerhed | Valgfag og proces |
|---|---|---|
| [admin](admin.md) | [Vurdering](admin-sikkerhed.md) | [Proces](admin-valgfag.md) |
| [annuller-reservation](annuller-reservation.md) | [Vurdering](annuller-reservation-sikkerhed.md) | [Proces](annuller-reservation-valgfag.md) |
| [brugeroprettelse](brugeroprettelse.md) | [Vurdering](brugeroprettelse-sikkerhed.md) | [Proces](brugeroprettelse-valgfag.md) |
| [gives-vaek](gives-vaek.md) | [Vurdering](gives-vaek-sikkerhed.md) | [Proces](gives-vaek-valgfag.md) |
| [login](login.md) | [Vurdering](login-sikkerhed.md) | [Proces](login-valgfag.md) |
| [marker-som-afhentet](marker-som-afhentet.md) | [Vurdering](marker-som-afhentet-sikkerhed.md) | [Proces](marker-som-afhentet-valgfag.md) |
| [min-side](min-side.md) | [Vurdering](min-side-sikkerhed.md) | [Proces](min-side-valgfag.md) |
| [opret-annonce](opret-annonce.md) | [Vurdering](opret-annonce-sikkerhed.md) | [Proces](opret-annonce-valgfag.md) |
| [opret-foresporgsel](opret-foresporgsel.md) | [Vurdering](opret-foresporgsel-sikkerhed.md) | [Proces](opret-foresporgsel-valgfag.md) |
| [reserver-annonce](reserver-annonce.md) | [Vurdering](reserver-annonce-sikkerhed.md) | [Proces](reserver-annonce-valgfag.md) |
| [soeges](soeges.md) | [Vurdering](soeges-sikkerhed.md) | [Proces](soeges-valgfag.md) |
| [vis-annonce](vis-annonce.md) | [Vurdering](vis-annonce-sikkerhed.md) | [Proces](vis-annonce-valgfag.md) |

Se også [afhængigheders sikkerhed](afhaengigheder-sikkerhed.md).

## Status og vedligeholdelse

Oversigtsdokumenterne er baseret på læsning af udvalgt kode ved commit `07199ab9fa404448f799b4462907e5d6144981d0`. De er ikke en ny sikkerhedsaudit eller testkørsel. Funktionsdokumenter indeholder også historiske beslutninger: læs senere rettelser, før en ældre status bruges som beskrivelse af den aktuelle løsning.

Ved en ændring opdateres den berørte specifikation, relevante diagrammer og testresultater. Skriv dato, commit og faktisk resultat; markér planlagte tests som planlagte. Rapporten til eksamen er en kort faglig udvælgelse af materialet, ikke en kopi af alle dokumenter.
