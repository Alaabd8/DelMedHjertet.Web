namespace DelMedHjertet.Application.Users;

// Det, Profil viser fra profilen. E-mailen hører til Identity-kontoen og vises fra login-cookien i Web (MS3).
public record MyProfile(string Name);
