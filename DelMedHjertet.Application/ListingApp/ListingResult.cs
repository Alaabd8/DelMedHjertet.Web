namespace DelMedHjertet.Application.ListingApp;

public sealed record ListingResult(int? ListingId, string[] Errors)
{
    public bool Succeeded => ListingId is not null && Errors.Length == 0;
    public static ListingResult Failure(params string[] errors) => new(null, errors);
}
