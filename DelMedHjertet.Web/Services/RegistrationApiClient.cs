using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.UserApp;

namespace DelMedHjertet.Web.Services;

public sealed class RegistrationApiClient(HttpClient client)
{
    public async Task<RegistrationResult> RegisterAsync(UserCommand command)
    {
        try
        {
            using var response = await client.PostAsJsonAsync("api/users", command);
            var body = await response.Content.ReadAsStringAsync();

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return RegistrationResult.Failure("For mange forsøg. Vent et minut og prøv igen.");

            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.BadRequest)
            {
                var result = JsonSerializer.Deserialize<RegistrationResult>(body,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));

                if (result is not null)
                    return result;
            }

            if (!string.IsNullOrWhiteSpace(body))
                return RegistrationResult.Failure($"API-svar ({(int)response.StatusCode}): {body}");

            return RegistrationResult.Failure(
                $"API-svar ({(int)response.StatusCode}): {response.ReasonPhrase ?? "Ukendt fejl"}");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return RegistrationResult.Failure($"Kunne ikke kontakte registrerings-API'et: {exception.Message}");
        }
    }
}
