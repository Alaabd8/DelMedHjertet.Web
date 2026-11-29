namespace DelMedHjertet.Application.Reservations;

// Reservationen blev ændret af en anden mellem læsning og gemning (X1). Infrastructure oversætter EF's
// samtidighedsfejl til denne, så handleren ikke skal kende EF (DIP).
public class ReservationChangedException : Exception
{
    public ReservationChangedException(Exception innerException)
        : base("Reservationen blev ændret af en anden i mellemtiden.", innerException)
    {
    }
}
