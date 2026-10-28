using System.Globalization;
using System.Security.Claims;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Authentication;

namespace DelMedHjertet.Web.Admin;

// AD13: en admin-cookie holder højst 1 time fra login. Almindelige brugere beholder 8 timer.
public static class AdminSession
{
    public const string SignedInKey = "dmh.signed-in-utc"; // gemmes i cookien ved login (OnSigningIn)
    public const int MaxMinutes = 60;

    // Grænsen kan sættes lavere i konfigurationen (Admin:MaxSessionMinutes), fx for at afprøve den, men aldrig højere.
    public static TimeSpan MaxAge(int? configuredMinutes) =>
        TimeSpan.FromMinutes(Math.Clamp(configuredMinutes ?? MaxMinutes, 1, MaxMinutes));

    public static bool IsExpired(ClaimsPrincipal principal, AuthenticationProperties properties, DateTimeOffset now,
        TimeSpan maxAge)
    {
        if (!principal.IsInRole(Roles.Admin))
            return false;

        // En admin-cookie uden login-tidspunkt (fx fra før denne regel) regnes som udløbet. Så skal admin logge ind igen.
        if (!properties.Items.TryGetValue(SignedInKey, out var value)
            || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
                out var signedIn))
            return true;

        return now - signedIn > maxAge;
    }
}
