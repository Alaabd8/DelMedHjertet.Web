namespace DelMedHjertet.Application.Reservations;

// Reservationen blev ændret af en anden (fx annulleret) mellem læsning og gemning (X1). Application bestemmer, hvordan
// det ser ud. Infrastructure oversætter EF's samtidighedsfejl til denne, så handleren ikke skal kende EF (DIP).
public class ReservationChangedException : Exception
{
    public ReservationChangedException(Exception innerException)
        : base("Reservationen blev ændret af en anden i mellemtiden.", innerException)
    {
    }
}
