using DelMedHjertet.Domain.Users;

namespace DelMedHjertet.Application.Users;

public class UpdateNameCommandHandler(IUserRepository users)
{
    // identityUserId kommer fra login (tokenet). Man kan kun rette sit eget navn (MS5).
    public async Task<UpdateNameResult> HandleAsync(string identityUserId, UpdateNameCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Samme regel og besked som ved oprettelse (MS4). User.ChangeName tjekker igen (dybdeforsvar).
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
