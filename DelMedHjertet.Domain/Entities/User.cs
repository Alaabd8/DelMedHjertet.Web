namespace DelMedHjertet.Domain.Entities;

public sealed class User : EntityBase
{
    public const int MaxNameLength = 100;
    public string IdentityUserId { get; private set; } = "";
    public string Name { get; private set; } = "";

    private User() { } // EF Core

    public User(string identityUserId, string name)
    {
        if (string.IsNullOrWhiteSpace(identityUserId) || identityUserId.Length > 450)
            throw new ArgumentException("Ugyldigt bruger-ID.", nameof(identityUserId));
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
            throw new ArgumentException("Navn skal være mellem 1 og 100 tegn.", nameof(name));
        IdentityUserId = identityUserId;
        Name = name.Trim();
    }
}
