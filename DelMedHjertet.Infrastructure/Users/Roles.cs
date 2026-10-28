namespace DelMedHjertet.Infrastructure.Users;

// Navnet på rollen ét sted, så Identity, API'ets politik og Web bruger præcis samme tekst.
// Ligger i Infrastructure, fordi roller hører til autorisationen og ikke til domænet.
public static class Roles
{
    public const string Admin = "Admin";
}
