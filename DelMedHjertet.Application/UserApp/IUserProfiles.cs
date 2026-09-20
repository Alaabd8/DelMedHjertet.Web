namespace DelMedHjertet.Application.UserApp;

public interface IUserProfiles
{
    // Finder profilens ID ud fra Identity-kontoens ID.
    Task<int?> FindProfileIdAsync(string identityUserId, CancellationToken cancellationToken = default);
}
