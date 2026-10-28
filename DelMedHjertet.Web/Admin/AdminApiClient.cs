using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.Listings;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Web.ApiTokens;

namespace DelMedHjertet.Web.Admin;

// Kalder /api/admin/... med et token, der har "role": "Admin". Bruges kun fra admin-siderne, som kræver rollen.
// API'et tjekker rollen igen i databasen (AD4).
public class AdminApiClient(HttpClient client, ApiTokenIssuer tokens, ILogger<AdminApiClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string TooMany = "Du har lavet mange admin-handlinger. Prøv igen om en time."; // AD15

    public Task<AdminListingPage?> GetListingsAsync(string identityUserId, int page,
        CancellationToken cancellationToken = default) =>
        GetAsync<AdminListingPage>(identityUserId, $"api/admin/listings?page={page}", cancellationToken);

    public Task<AdminUserPage?> GetUsersAsync(string identityUserId, int page,
        CancellationToken cancellationToken = default) =>
        GetAsync<AdminUserPage>(identityUserId, $"api/admin/users?page={page}", cancellationToken);

    public async Task<RemoveListingResult> RemoveListingAsync(string identityUserId, int listingId,
        CancellationToken cancellationToken = default)
    {
        var failure = new RemoveListingResult(RemoveListingOutcome.NotFound, false,
            "Opslaget kunne ikke fjernes. Prøv igen senere.");
        try
        {
            using var request = Request(HttpMethod.Post, $"api/admin/listings/{listingId}/remove", identityUserId);
            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return failure with { Error = TooMany };
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return RemoveListingResult.Forbidden;
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound)
                return await response.Content.ReadFromJsonAsync<RemoveListingResult>(Json, cancellationToken)
                    ?? failure;

            logger.LogWarning("Admin API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return failure;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Admin API call failed.");
            return failure;
        }
    }

    public async Task<DeleteUserResult> DeleteUserAsync(string identityUserId, int userId,
        CancellationToken cancellationToken = default)
    {
        var failure = new DeleteUserResult(DeleteUserOutcome.NotFound, "Brugeren kunne ikke slettes. Prøv igen senere.");
        try
        {
            using var request = Request(HttpMethod.Delete, $"api/admin/users/{userId}", identityUserId);
            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return failure with { Error = TooMany };
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return DeleteUserResult.Forbidden;
            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
                return await response.Content.ReadFromJsonAsync<DeleteUserResult>(Json, cancellationToken) ?? failure;

            logger.LogWarning("Admin API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return failure;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Admin API call failed.");
            return failure;
        }
    }

    // null betyder, at listen ikke kunne hentes (ingen adgang, for mange kald eller fejl). Siden viser en besked.
    private async Task<T?> GetAsync<T>(string identityUserId, string path, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var request = Request(HttpMethod.Get, path, identityUserId);
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);

            logger.LogWarning("Admin API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Admin API call failed.");
            return null;
        }
    }

    private HttpRequestMessage Request(HttpMethod method, string path, string identityUserId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId, isAdmin: true));
        return request;
    }
}
