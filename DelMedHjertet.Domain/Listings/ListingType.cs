namespace DelMedHjertet.Domain.Listings;

// Hvilken vej tingen går. Starter ved 1, så en værdi, der ikke er sat (0), aldrig er en gyldig type (F3).
public enum ListingType
{
    Offer = 1,  // gives væk (annonce)
    Wanted = 2  // søges (forespørgsel)
}
