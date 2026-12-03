namespace DelMedHjertet.Infrastructure.ApiTokens;

// Fælles regler for adgangstokenet fra Web til API. Web laver tokenet, API'et validerer det (A15-A17).
public static class ApiTokenSettings
{
    public const string SigningKeyConfigName = "ApiToken:SigningKey";
    public const string Issuer = "DelMedHjertet.Web";
    public const string Audience = "DelMedHjertet.API";
    public const int MinKeyBytes = 32;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    public static byte[] SigningKeyBytes(string? base64Key)
    {
        if (string.IsNullOrWhiteSpace(base64Key))
            throw new InvalidOperationException($"{SigningKeyConfigName} mangler. Sæt den med dotnet user-secrets.");

        byte[] key;
        try
        {
            key = Convert.FromBase64String(base64Key);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{SigningKeyConfigName} skal være base64.");
        }

        if (key.Length < MinKeyBytes)
            throw new InvalidOperationException($"{SigningKeyConfigName} skal være mindst {MinKeyBytes} byte.");
        return key;
    }
}
