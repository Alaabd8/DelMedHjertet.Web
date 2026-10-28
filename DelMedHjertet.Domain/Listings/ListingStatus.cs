namespace DelMedHjertet.Domain.Listings;

// Starter ved 1, så en værdi, der ikke er sat (0), aldrig er gyldig.
public enum ListingStatus
{
    Active = 1,
    Removed = 2 // fjernet af admin (AD7). Opslaget bliver i databasen, men vises ingen steder
}
