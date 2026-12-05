# Domænemodel

Begrebsmodel for projektets kerne, ikke et komplet databaseskema. En bruger kan både være giver og modtager.

```mermaid
erDiagram
    BRUGER ||--o{ OPSLAG : ejer
    BRUGER ||--o{ RESERVATION : foretager
    OPSLAG ||--o{ RESERVATION : har_historik
```

- Opslag er enten et tilbud (Offer) eller en efterlysning (Wanted). Kun tilbud kan reserveres.
- Ét opslag kan have flere reservationer gennem tiden, men højst én med status Active eller PickedUp. Annullerede reservationer tæller ikke i denne begrænsning.
- En bruger kan ikke reservere sit eget opslag.
- En aktiv reservation kan annulleres eller markeres som afhentet efter kontrol af rettigheder.
- Admin er en rolle knyttet til identitetskontoen. Der findes ikke en særskilt Admin-domæneentitet. Rollen er udeladt fra kernemodellen; se [admin](../admin.md).

Domæneprofilen User har sit eget id og en IdentityUserId, som forbinder profilen med Identity-kontoen. Loginoplysninger er ikke felter på domæneprofilen.
