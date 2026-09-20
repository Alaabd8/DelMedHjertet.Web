using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace DelMedHjertet.Web.Services;

// Udsteder et kortlivet token, så API'et ved, hvilken bruger Web handler på vegne af.
public sealed class ApiTokenIssuer
{
    private readonly SymmetricSecurityKey key;

    public ApiTokenIssuer(IConfiguration configuration)
    {
        var signingKey = configuration["ApiAuth:SigningKey"];
        if (string.IsNullOrEmpty(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
            throw new InvalidOperationException("ApiAuth:SigningKey mangler eller er for kort (mindst 32 tegn).");
        key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }

    public string Issue(string identityUserId) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = "delmedhjertet-web",
        Audience = "delmedhjertet-api",
        Claims = new Dictionary<string, object> { ["sub"] = identityUserId },
        Expires = DateTime.UtcNow.AddMinutes(2),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
    });
}
