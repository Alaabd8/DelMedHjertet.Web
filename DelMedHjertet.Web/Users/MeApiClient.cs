using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.Users;
using DelMedHjertet.Web.ApiTokens;

namespace DelMedHjertet.Web.Users;

// Profilen på Min side. Kalder /api/me med et token for den indloggede bruger. Intet bruger-id i adressen (MS5).
public class MeApiClient(HttpClient client, ApiTokenIssuer tokens, ILogger<MeApiClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<MyProfile?> GetProfileAsync(string identityUserId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.OK)
                return await response.Content.ReadFromJsonAsync<MyProfile>(Json, cancellationToken);

            logger.LogWarning("Profile API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Profile API call failed.");
            return null;
        }
    }

    public async Task<UpdateNameResult> UpdateNameAsync(string identityUserId, UpdateNameCommand command,
        CancellationToken cancellationToken = default)
    {
        const string GenericError = "Navnet kunne ikke ændres. Prøv igen senere.";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, "api/me/name")
            {
                Content = JsonContent.Create(command)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.CreateToken(identityUserId));

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return UpdateNameResult.Failure("Du har ændret dit navn mange gange. Prøv igen om en time.");

            if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest)
            {
                var result = await response.Content.ReadFromJsonAsync<UpdateNameResult>(Json, cancellationToken);
                if (result is not null)
                    return result;
            }

            logger.LogWarning("Profile API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return UpdateNameResult.Failure(GenericError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Profile API call failed.");
            return UpdateNameResult.Failure(GenericError);
        }
    }
}
