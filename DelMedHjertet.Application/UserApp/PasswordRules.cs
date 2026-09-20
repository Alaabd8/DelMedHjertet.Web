namespace DelMedHjertet.Application.UserApp;

// Ét sted for adgangskodens regler, så handler, Identity og formular altid er enige.
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static readonly string Message =
        $"Adgangskoden skal være mellem {MinLength} og {MaxLength} tegn og indeholde mindst ét stort bogstav, ét lille bogstav og ét tal.";

    public static bool IsValid(string? password) =>
        !string.IsNullOrEmpty(password)
        && password.Length >= MinLength
        && password.Length <= MaxLength
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit);
}
