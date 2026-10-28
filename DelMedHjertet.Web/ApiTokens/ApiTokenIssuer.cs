using DelMedHjertet.Infrastructure.ApiTokens;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DelMedHjertet.Web.ApiTokens;

// Laver det korte adgangstoken, som Web-serveren sender til API'et. Tokenet forlader aldrig serveren (A16).
public class ApiTokenIssuer(byte[] signingKey, TimeProvider time)
{
    private readonly JsonWebTokenHandler handler = new();
    private readonly SigningCredentials credentials =
        new(new SymmetricSecurityKey(signingKey), SecurityAlgorithms.HmacSha256);

    // isAdmin sættes kun af AdminApiClient, som bruges fra sider, der kræver rollen. API'et tjekker rollen igen i
    // databasen, så et token med "role" alene giver ikke adgang (AD4).
    public string CreateToken(string identityUserId, bool isAdmin = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        var now = time.GetUtcNow().UtcDateTime;

        var claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = identityUserId };
        if (isAdmin)
            claims["role"] = Roles.Admin; // AD3: API'ets politik "admin"

        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiTokenSettings.Issuer,
            Audience = ApiTokenSettings.Audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + ApiTokenSettings.Lifetime,
            SigningCredentials = credentials
        });
    }
}
