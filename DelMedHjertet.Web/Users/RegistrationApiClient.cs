using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.Users;

namespace DelMedHjertet.Web.Users;

public class RegistrationApiClient(HttpClient client, ILogger<RegistrationApiClient> logger)
{
    private const string GenericError = "Registreringen mislykkedes. Prøv igen senere.";

    public async Task<RegistrationResult> RegisterAsync(UserCommand command)
    {
        try
        {
            using var response = await client.PostAsJsonAsync("api/users", command);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return RegistrationResult.Failure("For mange forsøg. Vent et minut og prøv igen.");

            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.BadRequest)
            {
                var body = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<RegistrationResult>(body,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));

                if (result is not null)
                    return result;
            }

            logger.LogWarning("Registration API returned unexpected status {StatusCode}.", (int)response.StatusCode);
            return RegistrationResult.Failure(GenericError);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Registration API call failed.");
            return RegistrationResult.Failure(GenericError);
        }
    }
}
