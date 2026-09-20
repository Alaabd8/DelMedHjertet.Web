namespace DelMedHjertet.Domain;

// Bruges, når en forretningsregel brydes. Beskeden er skrevet til brugeren.
public sealed class DomainValidationException(string message) : Exception(message);
