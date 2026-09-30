using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;

namespace DelMedHjertet.Web.Components.Account;

public enum PasswordConfirmationResult
{
    Correct = 1,
    Wrong = 2,
    LockedOut = 3
}

// P1: Når Min side beder om adgangskoden (skift adgangskode, slet konto), skal forkerte forsøg tælle i samme lockout
// som ved login (L3/L4: 5 forsøg, 15 minutter). UserManager.CheckPasswordAsync gør det ikke af sig selv.
// Én fælles klasse, så reglen ikke skrives to gange.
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
