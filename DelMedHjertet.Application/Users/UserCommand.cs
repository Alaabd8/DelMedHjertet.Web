namespace DelMedHjertet.Application.Users;

// En class og ikke en record, fordi en record laver en ToString, der ville vise adgangskoden, fx i en log.
public class UserCommand
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
