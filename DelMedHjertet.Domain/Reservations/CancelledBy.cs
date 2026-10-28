namespace DelMedHjertet.Domain.Reservations;

// Hvem annullerede? En rolle siger det samme som et bruger-id, uden en ny fremmednøgle til brugerne (AR6).
// Hvilken admin det var, står i revisionsloggen (AD12).
public enum CancelledBy
{
    Reserver = 1,
    Owner = 2,
    Admin = 3 // opslaget blev fjernet af admin (AD7)
}
