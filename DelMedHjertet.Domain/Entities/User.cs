namespace DelMedHjertet.Domain.Entities;

public sealed class User : EntityBase
{
    public const int MaxNameLength = 100;
    public string Id { get; private set; } = "";
    public string Name { get; private set; } = "";

    private User() { } // EF Core

    public User(string id, string name)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 450)
            throw new ArgumentException("Ugyldigt bruger-ID.", nameof(id));
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
            throw new ArgumentException("Navn skal være mellem 1 og 100 tegn.", nameof(name));
        Id = id;
        Name = name.Trim();
    }
}
