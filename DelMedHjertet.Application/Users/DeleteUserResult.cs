namespace DelMedHjertet.Application.Users;

public enum DeleteUserOutcome
{
    Deleted = 1,
    NotFound = 2,
    Forbidden = 3,      // den, der spørger, er ikke admin (AD3, AD4)
    CannotDeleteSelf = 4,  // AD10
    CannotDeleteAdmin = 5  // AD10
}

public record DeleteUserResult(DeleteUserOutcome Outcome, string? Error)
{
    public bool Succeeded => Outcome == DeleteUserOutcome.Deleted;

    public static readonly DeleteUserResult Deleted = new(DeleteUserOutcome.Deleted, null);
    public static readonly DeleteUserResult NotFound = new(DeleteUserOutcome.NotFound, "Brugeren findes ikke.");
    public static readonly DeleteUserResult Forbidden = new(DeleteUserOutcome.Forbidden, "Ingen adgang.");
    public static readonly DeleteUserResult CannotDeleteSelf =
        new(DeleteUserOutcome.CannotDeleteSelf, "Du kan ikke slette din egen konto her.");
    public static readonly DeleteUserResult CannotDeleteAdmin =
        new(DeleteUserOutcome.CannotDeleteAdmin, "En admin kan ikke slettes her.");
}
