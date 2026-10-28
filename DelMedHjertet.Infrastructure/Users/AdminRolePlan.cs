namespace DelMedHjertet.Infrastructure.Users;

// Hvem skal have og miste admin-rollen? Ren logik uden database, så reglen kan testes (AD17).
// Listen i konfigurationen bestemmer alt: på listen giver rollen, ikke på listen fjerner den.
public record AdminRolePlan(IReadOnlyList<string> ToAdd, IReadOnlyList<string> ToRemove)
{
    // currentAdminIds: konti, der har rollen nu. wantedIds: konti, der findes og står på listen.
    public static AdminRolePlan Create(IEnumerable<string> currentAdminIds, IEnumerable<string> wantedIds)
    {
        var current = currentAdminIds.ToHashSet(StringComparer.Ordinal);
        var wanted = wantedIds.ToHashSet(StringComparer.Ordinal);

        return new AdminRolePlan(
            wanted.Except(current).Order(StringComparer.Ordinal).ToList(),
            current.Except(wanted).Order(StringComparer.Ordinal).ToList());
    }
}
