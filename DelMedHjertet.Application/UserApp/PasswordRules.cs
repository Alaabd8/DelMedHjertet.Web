namespace DelMedHjertet.Application.UserApp;

// Ét sted for adgangskodens længde, så handler, Identity og formular altid er enige.
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;
}
