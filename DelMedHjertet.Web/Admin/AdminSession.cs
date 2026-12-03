using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Authentication;
using System.Globalization;
using System.Security.Claims;

namespace DelMedHjertet.Web.Admin;

// AD13: en admin-cookie holder højst 1 time fra login. Almindelige brugere beholder 8 timer.
public static class AdminSession
{
    public const string SignedInKey = "dmh.signed-in-utc";
    public const int MaxMinutes = 60;

    public static TimeSpan MaxAge(int? configuredMinutes) =>
        TimeSpan.FromMinutes(Math.Clamp(configuredMinutes ?? MaxMinutes, 1, MaxMinutes));

    public static bool IsExpired(ClaimsPrincipal principal, AuthenticationProperties properties, DateTimeOffset now,
        TimeSpan maxAge)
    {
        if (!principal.IsInRole(Roles.Admin))
            return false;

        if (!properties.Items.TryGetValue(SignedInKey, out var value)
            || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
                out var signedIn))
            return true;

        return now - signedIn > maxAge;
    }
}
