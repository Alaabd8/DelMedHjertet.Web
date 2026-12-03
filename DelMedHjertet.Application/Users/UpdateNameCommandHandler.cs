using DelMedHjertet.Domain.Users;

namespace DelMedHjertet.Application.Users;

public class UpdateNameCommandHandler(IUserRepository users)
{
    public async Task<UpdateNameResult> HandleAsync(string identityUserId, UpdateNameCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var trimmed = command.Name?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Length > User.MaxNameLength)
            return UpdateNameResult.Failure("Navn skal være mellem 1 og 100 tegn.");

        var user = string.IsNullOrWhiteSpace(identityUserId)
            ? null
            : await users.GetByIdentityUserIdAsync(identityUserId, cancellationToken);
        if (user is null)
            return UpdateNameResult.Failure("Din profil blev ikke fundet. Log ind igen.");

        user.ChangeName(trimmed);
        await users.UpdateAsync(user, cancellationToken);
        return new UpdateNameResult(user.Name, []);
    }
}
