namespace DelMedHjertet.Application.Users;

public record UpdateNameResult(string? Name, string[] Errors)
{
    public bool Succeeded => Name is not null && Errors.Length == 0;
    public static UpdateNameResult Failure(params string[] errors) => new(null, errors);
}
