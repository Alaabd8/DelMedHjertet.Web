namespace DelMedHjertet.Application.UserApp;

public sealed record RegistrationResult(string? UserId, string[] Errors)
{
    public bool Succeeded => UserId is not null && Errors.Length == 0;
    public static RegistrationResult Failure(params string[] errors) => new(null, errors);
}
