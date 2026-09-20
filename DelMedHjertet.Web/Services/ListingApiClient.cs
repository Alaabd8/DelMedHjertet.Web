using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DelMedHjertet.Application.ListingApp;
using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Web.Services;

public sealed record ListingsLoad(IReadOnlyList<ListingSummary> Items, string? Error);

public sealed class ListingApiClient(HttpClient client, ApiTokenIssuer tokens)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ListingsLoad> ListAsync(ListingCategory? category)
    {
        try
        {
            var url = category is null ? "api/listings" : $"api/listings?category={(int)category}";
            var items = await client.GetFromJsonAsync<List<ListingSummary>>(url, Json);
            return new ListingsLoad(items ?? [], null);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new ListingsLoad([], "Annoncerne kunne ikke hentes lige nu. Prøv igen senere.");
        }
    }

    public async Task<ListingResult> CreateAsync(string identityUserId, CreateListingCommand command)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/listings")
            {
                Content = JsonContent.Create(command, options: Json)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.Issue(identityUserId));
            using var response = await client.SendAsync(request);

            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.BadRequest)
            {
                var result = await response.Content.ReadFromJsonAsync<ListingResult>(Json);
                if (result is not null) return result;
            }
            return ListingResult.Failure(response.StatusCode == HttpStatusCode.Unauthorized
                ? "Du skal være logget ind."
                : "Annoncen kunne ikke oprettes. Prøv igen senere.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return ListingResult.Failure("Annoncen kunne ikke oprettes. Prøv igen senere.");
        }
    }
}
