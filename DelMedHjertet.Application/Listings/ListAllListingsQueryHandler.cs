using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Application.Listings;

public class ListAllListingsQueryHandler(IUserRoles roles, IAdminListingQueries queries)
{
    public const int PageSize = 20; // AD6
    public const int MaxPage = int.MaxValue / PageSize;

    // identityUserId er den, der spørger (fra tokenet). Returnerer null, hvis den ikke er admin (AD3, AD4).
    public async Task<AdminListingPage?> HandleAsync(string identityUserId, int page,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId) || !await roles.IsAdminAsync(identityUserId, cancellationToken))
            return null;

        if (page < 1)
            page = 1;
        if (page > MaxPage)
            return new AdminListingPage([], page, HasPrevious: true, HasNext: false);

        // Henter én ekstra for at vide, om der findes en næste side (samme mønster som Gives væk).
        var found = await queries.GetListingPageAsync((page - 1) * PageSize, PageSize + 1, cancellationToken);
        return new AdminListingPage(found.Take(PageSize).ToList(), page, HasPrevious: page > 1,
            HasNext: found.Count > PageSize);
    }
}
