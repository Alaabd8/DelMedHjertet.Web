namespace DelMedHjertet.Application.Reservations;

// Application bestemmer, hvordan "allerede reserveret" ser ud. Infrastructure oversætter databasens unik-fejl til
// denne, så handleren ikke skal kende SQL Server (DIP).
public class ListingAlreadyReservedException : Exception
{
    public ListingAlreadyReservedException(Exception innerException)
        : base("Annoncen har allerede en aktiv reservation.", innerException)
    {
    }
}
