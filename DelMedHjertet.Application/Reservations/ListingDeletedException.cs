namespace DelMedHjertet.Application.Reservations;

// K2: ejeren slettede opslaget, mens reservationen blev gemt. Infrastructure oversætter databasens fremmednøglefejl
// til denne, så handleren ikke skal kende SQL Server (DIP).
public class ListingDeletedException : Exception
{
    public ListingDeletedException(Exception innerException)
        : base("Annoncen blev slettet, mens den blev reserveret.", innerException)
    {
    }
}
