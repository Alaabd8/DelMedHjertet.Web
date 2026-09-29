using System.Globalization;

namespace DelMedHjertet.Web.Listings;

// Databasen gemmer UTC. Brugeren ser dansk dato, fx "28. september 2026". Bruges af både listen og detaljesiden.
public static class ListingDateText
{
    private static readonly CultureInfo DanishCulture = CultureInfo.GetCultureInfo("da-DK");
    private static readonly TimeZoneInfo DanishTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static string Danish(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, DanishTime).ToString("d. MMMM yyyy", DanishCulture);
}
