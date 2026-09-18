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
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return RegistrationResult.Failure("For mange forsøg. Vent et minut og prøv igen.");
            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.BadRequest)
            {
                var result = await response.Content.ReadFromJsonAsync<RegistrationResult>();
                if (result is not null && result.Errors is not null &&
                    (response.StatusCode == HttpStatusCode.Created ? result.Succeeded : !result.Succeeded))
                    return result;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Never display server exceptions or log the registration payload.
        }
        return RegistrationResult.Failure(
            "Svaret kunne ikke bekræftes. Tjek om kontoen er oprettet, før du prøver igen.");
    }
}
