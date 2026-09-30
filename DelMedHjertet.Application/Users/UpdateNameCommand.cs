namespace DelMedHjertet.Application.Users;

// Kun det nye navn. Hvilken bruger kommer fra tokenet, aldrig fra kommandoen (MS5).
public class UpdateNameCommand
{
    public string Name { get; set; } = "";
}
