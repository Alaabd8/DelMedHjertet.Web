namespace DelMedHjertet.Application.Users;

public class GetMyProfileQueryHandler(IUserRepository users)
{
    // Kun den indloggede brugers egen profil. Der er intet id at ændre (MS5).
    public async Task<MyProfile?> HandleAsync(string identityUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return null;

        var user = await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        return user is null ? null : new MyProfile(user.Name);
    }
}
