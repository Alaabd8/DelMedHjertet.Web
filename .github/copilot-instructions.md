# Copilot Instructions

## Project Guidelines
- Test skal kun teste forretningslogik og ikke mere; undgå at lægge database-, Identity- eller infrastrukturforsøg ind i tests medmindre det er nødvendigt for ren forretningslogik.

## NuGet-opdateringer før merge
- Kontrollér NuGet-pakker før merge til master, og opdatér til nyeste stabile kompatible version. Brug ikke automatisk prerelease-versioner.
- Vurder breaking changes og target framework ved major-opdateringer. Hold beslægtede pakker konsistente på tværs af projekter.
- Restore, build og forretningslogiske tests skal bestå efter opdateringen. Dokumentér relevante manuelle kontroller.
- Dokumentér og begrund udsatte opdateringer i PR'en; skjul ikke inkompatibilitet ved blot at ignorere pakken.
- Se docs/nuget-opdateringer.md. Dependabot foreslår opdateringer; merge kræver gennemgang.
