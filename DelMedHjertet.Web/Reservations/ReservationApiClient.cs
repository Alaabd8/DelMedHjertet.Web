using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.Reservations;
using DelMedHjertet.Web.ApiTokens;

namespace DelMedHjertet.Web.Reservations;

public class ReservationApiClient(HttpClient client, ApiTokenIssuer tokens, ILogger<ReservationApiClient> logger)
{
    private const string GenericError = "Annoncen kunne ikke reserveres. Prøv igen senere.";

    // Hvem har reserveret? Returnerer null, hvis brugeren ikke må se det, der ingen reservation er, eller noget
    // går galt. Siden viser så bare "Reserveret" uden navn (RV16).
    public async Task<ReservationDetails?> GetAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/listings/{listingId}/reservation");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                return await response.Content.ReadFromJsonAsync<ReservationDetails>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);

            if (response.StatusCode != HttpStatusCode.NotFound)
                logger.LogWarning("Reservation API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Reservation API call failed.");
            return null;
        }
    }

    // Annullér den aktive reservation (AR2, AR3). API'et afgør, om brugeren må.
    public async Task<CancelReservationResult> CancelAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/listings/{listingId}/reservation");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return Failed("Du har prøvet mange gange. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Reservation API rejected the access token.");
                return Failed("Du skal logge ind igen.");
            }

            // 200 og 404 har begge et CancelReservationResult med en dansk besked.
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound)
            {
                var result = await response.Content.ReadFromJsonAsync<CancelReservationResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Reservation API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return Failed("Reservationen kunne ikke annulleres. Prøv igen senere.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Reservation API call failed.");
            return Failed("Reservationen kunne ikke annulleres. Prøv igen senere.");
        }
    }

    // Markér som afhentet (MA4). API'et afgør, om brugeren er ejeren.
    public async Task<MarkPickedUpResult> MarkPickedUpAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"api/listings/{listingId}/reservation/pickup");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return new(MarkPickedUpOutcome.NotFound, "Du har prøvet mange gange. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Reservation API rejected the access token.");
                return new(MarkPickedUpOutcome.NotFound, "Du skal logge ind igen.");
            }

            // 200 og 404 har begge et MarkPickedUpResult med en dansk besked.
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound)
            {
                var result = await response.Content.ReadFromJsonAsync<MarkPickedUpResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Reservation API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return new(MarkPickedUpOutcome.NotFound, "Annoncen kunne ikke markeres som afhentet. Prøv igen senere.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Reservation API call failed.");
            return new(MarkPickedUpOutcome.NotFound, "Annoncen kunne ikke markeres som afhentet. Prøv igen senere.");
        }
    }

    private static CancelReservationResult Failed(string error) =>
        new(CancelReservationOutcome.NotFound, null, error);

    public async Task<ReserveListingResult> ReserveAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"api/listings/{listingId}/reservation");
            // Nyt token pr. kald, samme som ved oprettelse. Den, der reserverer, står kun i tokenet (RV2).
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return ReserveListingResult.NotAllowed("Du har prøvet at reservere mange gange. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Reservation API rejected the access token.");
                return ReserveListingResult.NotAllowed("Du skal logge ind igen.");
            }

            // 200, 400, 404 og 409 har alle et ReserveListingResult med en dansk besked.
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest
                or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
            {
                var result = await response.Content.ReadFromJsonAsync<ReserveListingResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Reservation API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return ReserveListingResult.NotAllowed(GenericError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Reservation API call failed.");
            return ReserveListingResult.NotAllowed(GenericError);
        }
    }
}
