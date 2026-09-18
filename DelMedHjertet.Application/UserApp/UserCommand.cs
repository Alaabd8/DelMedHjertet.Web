namespace DelMedHjertet.Application.UserApp;

// A class rather than a record prevents an automatically generated ToString exposing passwords.
public sealed class UserCommand
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
