using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using DelMedHjertet.Web.ApiTokens;

namespace DelMedHjertet.Web.Listings;

public class ListingApiClient(HttpClient client, ApiTokenIssuer tokens, ILogger<ListingApiClient> logger)
{
    private const string GenericError = "Opslaget kunne ikke oprettes. Prøv igen senere.";

    // Listen kræver ikke login. Returnerer null, hvis API'et ikke svarer som forventet (GV11).
    // Typen vælger endpointet: annoncer eller forespørgsler. Typen sendes ikke som parameter (SL3).
    public async Task<ListingPage?> GetPageAsync(ListingType type, int page, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = type == ListingType.Wanted ? "api/requests" : "api/listings";
            using var response = await client.GetAsync($"{path}?page={page}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                return await response.Content.ReadFromJsonAsync<ListingPage>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return null;
        }
    }

    // Visning kræver ikke login, så der sendes intet token med.
    // "Mine opslag" (MS9). Kun den indloggede brugers egne. Returnerer null, hvis noget går galt.
    public async Task<IReadOnlyList<MyListingSummary>?> GetMineAsync(string identityUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/me/listings");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                return await response.Content.ReadFromJsonAsync<List<MyListingSummary>>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return null;
        }
    }

    // Er man logget ind, sendes et token med, så API'et kan sætte IsMine (MS11). Anonyme sender intet token.
    public async Task<ListingLookup> GetAsync(int id, string? viewerIdentityUserId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/listings/{id}");
            if (!string.IsNullOrWhiteSpace(viewerIdentityUserId))
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", tokens.CreateToken(viewerIdentityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return ListingLookup.NotFound;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var listing = await response.Content.ReadFromJsonAsync<ListingDetails>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (listing is not null)
                    return ListingLookup.Found(listing);
            }

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return ListingLookup.Error;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return ListingLookup.Error;
        }
    }

    // Typen vælger endpointet. API'et sætter typen ud fra adressen, så den sendes ikke i JSON (F2).
    public async Task<CreateListingResult> CreateAsync(string identityUserId, ListingType type,
        CreateListingCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = type == ListingType.Wanted ? "api/requests" : "api/listings";
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(command)
            };
            // Nyt token pr. kald, så det aldrig gemmes eller genbruges.
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return CreateListingResult.Failure("Du har oprettet mange opslag på kort tid. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Listing API rejected the access token.");
                return CreateListingResult.Failure("Du skal logge ind igen.");
            }

            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.BadRequest)
            {
                var result = await response.Content.ReadFromJsonAsync<CreateListingResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return CreateListingResult.Failure(GenericError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return CreateListingResult.Failure(GenericError);
        }
    }

    // Ret eget opslag (RS). API'et afgør, om brugeren er ejeren (RS2), og om opslaget er låst (RS5).
    public async Task<EditListingResult> EditAsync(string identityUserId, int listingId, EditListingCommand command,
        CancellationToken cancellationToken = default)
    {
        const string editError = "Opslaget kunne ikke rettes. Prøv igen senere.";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/listings/{listingId}")
            {
                Content = JsonContent.Create(command)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests) // RS12
                return EditListingResult.Invalid("Du har rettet eller slettet mange opslag på kort tid. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Listing API rejected the access token.");
                return EditListingResult.Invalid("Du skal logge ind igen.");
            }

            // 200, 400, 404 og 409 har alle et EditListingResult med danske beskeder.
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest or HttpStatusCode.NotFound
                or HttpStatusCode.Conflict)
            {
                var result = await response.Content.ReadFromJsonAsync<EditListingResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return EditListingResult.Invalid(editError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return EditListingResult.Invalid(editError);
        }
    }

    // Slet eget opslag (RS7). API'et afgør, om brugeren er ejeren (RS2).
    public async Task<DeleteListingResult> DeleteAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        const string deleteError = "Opslaget kunne ikke slettes. Prøv igen senere.";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/listings/{listingId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests) // RS12
                return Failed("Du har rettet eller slettet mange opslag på kort tid. Prøv igen om en time.");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                logger.LogWarning("Listing API rejected the access token.");
                return Failed("Du skal logge ind igen.");
            }

            // 200 og 404 har begge et DeleteListingResult med en dansk besked.
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound)
            {
                var result = await response.Content.ReadFromJsonAsync<DeleteListingResult>(
                    new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Listing API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return Failed(deleteError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Listing API call failed.");
            return Failed(deleteError);
        }

        static DeleteListingResult Failed(string error) => new(DeleteListingOutcome.NotFound, error);
    }
}
