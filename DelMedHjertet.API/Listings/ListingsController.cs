using DelMedHjertet.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Listings;

[ApiController]
[Route("api/listings")]
[Authorize] // uden gyldigt token svarer API'et 401, før controlleren kører (A15)
public class ListingsController(CreateListingCommandHandler handler, ILogger<ListingsController> logger)
    : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("create-listing")]
    [RequestSizeLimit(32768)]
    public async Task<ActionResult<CreateListingResult>> Create(
        CreateListingCommand command, CancellationToken cancellationToken)
    {
        // Ejeren læses kun fra det signerede token, aldrig fra forespørgslen (A2).
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await handler.HandleAsync(identityUserId, command, cancellationToken);
            if (!result.Succeeded)
                return BadRequest(result);

            // Kun ID'er i loggen, aldrig tekst, navn, e-mail eller token (A13).
            logger.LogInformation("Listing {ListingId} created by user {IdentityUserId}.",
                result.ListingId, identityUserId);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Creating listing failed unexpectedly for user {IdentityUserId}.",
                identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke oprettes");
        }
    }
}
