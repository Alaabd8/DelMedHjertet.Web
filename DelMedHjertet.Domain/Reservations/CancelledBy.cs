namespace DelMedHjertet.Domain.Reservations;

// En rolle i stedet for et bruger-id, så der ikke kommer en ny fremmednøgle til brugerne (AR6).
public enum CancelledBy
{
    Reserver = 1,
    Owner = 2,
    Admin = 3 // opslaget blev fjernet af admin (AD7)
}
