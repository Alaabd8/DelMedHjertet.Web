using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;

namespace DelMedHjertet.Web.Components.Account;

public enum PasswordConfirmationResult
{
    Correct = 1,
    Wrong = 2,
    LockedOut = 3
}

// P1: forkerte adgangskoder på Min side tæller i samme lockout som login (L3, L4). CheckPasswordAsync gør det
// ikke selv. Én fælles klasse, så reglen ikke skrives to gange.
internal static class PasswordConfirmation
{
    public static async Task<PasswordConfirmationResult> CheckAsync(UserManager<ApplicationUser> users,
        ApplicationUser user, string password)
    {
        if (await users.IsLockedOutAsync(user))
            return PasswordConfirmationResult.LockedOut;

        if (await users.CheckPasswordAsync(user, password))
        {
            await users.ResetAccessFailedCountAsync(user); // som ved et rigtigt login
            return PasswordConfirmationResult.Correct;
        }

        await users.AccessFailedAsync(user); // tæller op og låser ved 5
        return await users.IsLockedOutAsync(user)
            ? PasswordConfirmationResult.LockedOut
            : PasswordConfirmationResult.Wrong;
    }

    public const string LockedOutMessage = "Kontoen er midlertidigt låst. Prøv igen om lidt.";
}
